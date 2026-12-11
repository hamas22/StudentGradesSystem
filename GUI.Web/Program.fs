open System
open System.IO
open System.Reflection
open System.Text.Json
open Microsoft.AspNetCore.Builder
open Microsoft.AspNetCore.Hosting
open Microsoft.AspNetCore.Http
open Microsoft.Extensions.DependencyInjection
open StudentGradesSystem.Core

[<CLIMutable>]
type StudentDto = { Id: int; Name: string; Grades: float array }

[<CLIMutable>]
type LoginRequest = { Username: string; Password: string }

[<CLIMutable>]
type GradeRequest = { Grade: float; Number: int }

// Use the same persistent file as the original Avalonia desktop app.
let directory = Path.Combine(Environment.GetFolderPath Environment.SpecialFolder.ApplicationData, "StudentGradesSystem")
Directory.CreateDirectory(directory) |> ignore
let dataFile = Path.Combine(directory, "students.json")
let jsonOptions = JsonSerializerOptions(PropertyNameCaseInsensitive = true, WriteIndented = true)
let gate = obj()

let toDto (s: Student) : StudentDto = { Id = s.Id; Name = s.Name; Grades = List.toArray s.Grades }
let fromDto (s: StudentDto) : Student = { Id = s.Id; Name = s.Name; Grades = if isNull s.Grades then [] else List.ofArray s.Grades }
let mutable students : Student list =
    if File.Exists(dataFile) then
        let data = JsonSerializer.Deserialize<StudentDto array>(File.ReadAllText(dataFile), jsonOptions)
        if isNull data then [] else data |> Array.map fromDto |> Array.toList
    else []

let writeData (data: Student list) =
    let temp = dataFile + ".tmp"
    File.WriteAllText(temp, JsonSerializer.Serialize(data |> List.map toDto |> List.toArray, jsonOptions))
    File.Move(temp, dataFile, true)

let persist (data: Student list) =
    try
        writeData data
        students <- data
        Results.Ok({| saved = true |})
    with _ -> Results.Problem("Could not save student data.")

let apply (result: Result<Student list, string>) =
    match result with
    | Ok data -> persist data
    | Error message -> Results.BadRequest(message)

let validGrades (grades: float array) =
    not (isNull grades) && Array.forall (fun g -> g >= 0.0 && g <= 100.0) grades

// All writes require an Admin session; viewers cannot modify data via the API.
let withUser (ctx: HttpContext) (action: unit -> IResult) =
    match ctx.Session.GetString("role") with
    | "Admin" | "Viewer" -> action ()
    | _ -> Results.Unauthorized()

let withAdmin (ctx: HttpContext) (action: unit -> IResult) =
    match ctx.Session.GetString("role") with
    | "Admin" -> lock gate action
    | "Viewer" -> Results.StatusCode(403)
    | _ -> Results.Unauthorized()

let fmt (v: float option) = v |> Option.map (sprintf "%.2f") |> Option.defaultValue "N/A"
let nullableAverage (grades: float list) =
    match GradeService.average grades with
    | Some value -> Nullable<float>(value)
    | None -> Nullable<float>()

let snapshot () =
    let passed, failed = StatisticsService.passFailCounts students
    let passRate, failRate = StatisticsService.passFailRates students
    let high, low = StatisticsService.highestAndLowest students
    let label (value: float option) =
        match value with
        | None -> "N/A"
        | Some grade ->
            let owner = students |> List.tryFind (fun s -> List.contains grade s.Grades)
            match owner with
            | Some s -> sprintf "%s (%.2f)" s.Name grade
            | None -> sprintf "%.2f" grade
    let rows =
        students |> List.sortBy (fun s -> s.Id)
        |> List.map (fun s -> {| id = s.Id; name = s.Name; grades = List.toArray s.Grades; average = nullableAverage s.Grades |})
        |> List.toArray
    {| students = rows
       stats = {| total = students.Length; classAverage = fmt (StatisticsService.classAverage students)
                  passed = passed; failed = failed; passRate = passRate; failRate = failRate
                  highest = label high; lowest = label low |} |}

let page =
    use stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("StudentGradesSystem.Index.html")
    use reader = new StreamReader(stream)
    reader.ReadToEnd()

let builder = WebApplication.CreateBuilder()
builder.WebHost.UseUrls("http://localhost:5050") |> ignore
builder.Services.AddDistributedMemoryCache() |> ignore
builder.Services.AddSession() |> ignore
let app = builder.Build()
app.UseSession() |> ignore

app.MapGet("/", Func<IResult>(fun () -> Results.Content(page, "text/html; charset=utf-8"))) |> ignore

app.MapPost("/api/login", Func<HttpContext, LoginRequest, IResult>(fun ctx request ->
    ctx.Session.Clear()
    match UserService.login request.Username request.Password with
    | Some user ->
        let role = match user.Role with | Admin -> "Admin" | Viewer -> "Viewer"
        ctx.Session.SetString("role", role)
        Results.Ok({| role = role |})
    | None -> Results.BadRequest("Invalid username or password."))) |> ignore

app.MapPost("/api/logout", Func<HttpContext, IResult>(fun ctx ->
    ctx.Session.Clear()
    Results.NoContent()
)) |> ignore

app.MapGet("/api/students/search", Func<HttpContext, string, IResult>(fun ctx name ->
    withUser ctx (fun () ->
        lock gate (fun () ->
            let matches = StudentService.searchStudents name students
            let rows =
                matches
                |> List.map (fun s ->
                    {| id = s.Id
                       name = s.Name
                       grades = List.toArray s.Grades
                       average = nullableAverage s.Grades |})
                |> List.toArray

            Results.Ok(rows)
        )
    )
)) |> ignore

app.MapGet("/api/students", Func<HttpContext, IResult>(fun ctx ->
    withUser ctx (fun () -> lock gate (fun () -> Results.Ok(snapshot ()))))) |> ignore

app.MapPost("/api/students", Func<HttpContext, StudentDto, IResult>(fun ctx dto ->
    withAdmin ctx (fun () ->
        if not (validGrades dto.Grades) then Results.BadRequest("Grades must be between 0 and 100.")
        else StudentService.add (fromDto dto) students |> apply))) |> ignore

app.MapPut("/api/students/{id:int}", Func<HttpContext, int, StudentDto, IResult>(fun ctx id dto ->
    withAdmin ctx (fun () ->
        if id <> dto.Id then Results.BadRequest("Student ID cannot be changed.")
        elif not (validGrades dto.Grades) then Results.BadRequest("Grades must be between 0 and 100.")
        else
            StudentService.update id dto.Name students
            |> Result.map (List.map (fun s -> if s.Id = id then { s with Grades = List.ofArray dto.Grades } else s))
            |> apply))) |> ignore

app.MapDelete("/api/students/{id:int}", Func<HttpContext, int, IResult>(fun ctx id ->
    withAdmin ctx (fun () -> StudentService.remove id students |> apply))) |> ignore

app.MapPost("/api/students/{id:int}/grades", Func<HttpContext, int, GradeRequest, IResult>(fun ctx id dto ->
    withAdmin ctx (fun () -> GradeService.addGrade id dto.Grade students |> apply))) |> ignore

app.MapPut("/api/students/{id:int}/grades", Func<HttpContext, int, GradeRequest, IResult>(fun ctx id dto ->
    withAdmin ctx (fun () -> GradeService.editGrade id dto.Number dto.Grade students |> apply))) |> ignore

// Class results report: letter grades, ranking, filters and distribution.
// Viewers can read it too ("Viewer: read-only access to grades and reports").
let reportRowDto (row: ReportRow) =
    {| rank = row.Rank |> Option.toNullable
       id = row.Student.Id
       name = row.Student.Name
       average = row.Average |> Option.toNullable
       letter = row.Letter |> Option.map ReportService.letterText |> Option.toObj
       status = ReportService.statusText row.Status |}

let withFilter (filterText: string) (action: ReportFilter -> IResult) =
    match ReportService.parseFilter filterText with
    | Some filter -> action filter
    | None -> Results.BadRequest("Unknown report filter.")

app.MapGet("/api/report", Func<HttpContext, string, IResult>(fun ctx filter ->
    withUser ctx (fun () -> withFilter filter (fun f ->
        lock gate (fun () ->
            let all = ReportService.build students
            let rows = all |> List.filter (ReportService.predicate f)
            let count status = all |> List.filter (fun r -> r.Status = status) |> List.length
            Results.Ok(
                {| rows = rows |> List.map reportRowDto |> List.toArray
                   distribution =
                       ReportService.distribution all
                       |> List.map (fun (letter, n) -> {| letter = ReportService.letterText letter; count = n |})
                       |> List.toArray
                   counts = {| passed = count Passed; atRisk = count AtRisk; failed = count Failed; noGrades = count NoGrades |} |})))))) |> ignore

app.MapGet("/api/report.csv", Func<HttpContext, string, IResult>(fun ctx filter ->
    withUser ctx (fun () -> withFilter filter (fun f ->
        let csv = lock gate (fun () -> ReportService.report f students |> ReportService.toCsv)
        // UTF-8 BOM so Excel shows Arabic names correctly.
        let bytes = Array.append (Text.Encoding.UTF8.GetPreamble()) (Text.Encoding.UTF8.GetBytes csv)
        Results.File(bytes, "text/csv; charset=utf-8", "class-report.csv"))))) |> ignore

app.MapPost("/api/save",Func<HttpContext, IResult>(fun ctx ->
    withAdmin ctx (fun () -> persist students))) |> ignore

printfn "Student Grades Management System - Web GUI"
printfn "Open Chrome at http://localhost:5050"
printfn "Data file: %s" dataFile
app.Run()
