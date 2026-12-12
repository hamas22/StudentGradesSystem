namespace StudentGradesSystem.Core

/// Letter grade of a student's average (Egyptian university scale).
type Letter =
    | A   // Excellent  85 - 100
    | B   // Very good  75 - 84.99
    | C   // Good       65 - 74.99
    | D   // Pass       50 - 64.99
    | F   // Fail       below 50

/// Where a student stands compared to the pass mark.
type Status =
    | Passed
    | AtRisk      // passed, but close to the pass mark
    | Failed
    | NoGrades    // no grades recorded yet, so not ranked

/// One line of the class results report.
type ReportRow = {
    Rank: int option
    Student: Student
    Average: float option
    Letter: Letter option
    Status: Status
}

/// Which rows of the report to show.
type ReportFilter =
    | All
    | ByStatus of Status
    | ByLetter of Letter
    | NeedsFollowUp   // AtRisk + Failed

module ReportService =
    /// A passing student within this margin above the pass mark is "At Risk".
    let atRiskMargin = 10.0

    let allLetters = [ A; B; C; D; F ]

    let toLetter (average: float) : Letter =
        match average with
        | avg when avg >= 85.0 -> A
        | avg when avg >= 75.0 -> B
        | avg when avg >= 65.0 -> C
        | avg when avg >= StatisticsService.passMark -> D
        | _ -> F

    let toStatus (average: float option) : Status =
        match average with
        | None -> NoGrades
        | Some avg when avg < StatisticsService.passMark -> Failed
        | Some avg when avg < StatisticsService.passMark + atRiskMargin -> AtRisk
        | Some _ -> Passed

    let letterText (letter: Letter) =
        match letter with
        | A -> "A"
        | B -> "B"
        | C -> "C"
        | D -> "D"
        | F -> "F"

    let statusText (status: Status) =
        match status with
        | Passed -> "Passed"
        | AtRisk -> "At Risk"
        | Failed -> "Failed"
        | NoGrades -> "No Grades"

    /// Turns one student into a report row (not ranked yet).
    let evaluate (student: Student) : ReportRow =
        let average = GradeService.average student.Grades
        { Rank = None
          Student = student
          Average = average
          Letter = average |> Option.map toLetter
          Status = toStatus average }

    /// Ranks students by average, highest first. Equal averages share the same
    /// rank and the next rank is skipped (1, 2, 2, 4). Ungraded students come
    /// last without a rank.
    let rank (rows: ReportRow list) : ReportRow list =
        // Compare averages rounded to 2 decimals, so 80.000000001 and 80 tie.
        let key (row: ReportRow) = row.Average |> Option.map (fun avg -> System.Math.Round(avg, 2))
        let graded, ungraded = rows |> List.partition (fun row -> row.Average.IsSome)
        let ranked =
            graded
            |> List.sortBy (fun row -> -(Option.get (key row)), row.Student.Id)
            |> List.groupBy key
            |> List.fold (fun (nextRank, acc) (_, group) ->
                let rankedGroup = group |> List.map (fun row -> { row with Rank = Some nextRank })
                nextRank + group.Length, acc @ rankedGroup) (1, [])
            |> snd
        ranked @ (ungraded |> List.sortBy (fun row -> row.Student.Id))

    /// A filter becomes a function that decides if a row stays.
    let predicate (filter: ReportFilter) : ReportRow -> bool =
        match filter with
        | All -> fun _ -> true
        | ByStatus status -> fun row -> row.Status = status
        | ByLetter letter -> fun row -> row.Letter = Some letter
        | NeedsFollowUp -> fun row -> row.Status = AtRisk || row.Status = Failed

    let parseFilter (text: string) : ReportFilter option =
        match (if isNull text then "" else text.Trim().ToLowerInvariant()) with
        | "" | "all" -> Some All
        | "passed" -> Some (ByStatus Passed)
        | "atrisk" -> Some (ByStatus AtRisk)
        | "failed" -> Some (ByStatus Failed)
        | "nogrades" -> Some (ByStatus NoGrades)
        | "followup" -> Some NeedsFollowUp
        | other ->
            allLetters |> List.tryFind (fun letter -> (letterText letter).ToLowerInvariant() = other)
            |> Option.map ByLetter

    /// The whole class, evaluated and ranked.
    let build : Student list -> ReportRow list =
        List.map evaluate >> rank

    /// The report after a filter: build, then keep the matching rows.
    let report (filter: ReportFilter) : Student list -> ReportRow list =
        build >> List.filter (predicate filter)

    /// How many students got each letter (always all five letters, in order).
    let distribution (rows: ReportRow list) : (Letter * int) list =
        allLetters
        |> List.map (fun letter -> letter, rows |> List.filter (fun row -> row.Letter = Some letter) |> List.length)

    let private csvField (value: string) =
        // A leading = + - @ makes Excel run the cell as a formula, so quote it.
        let safe = if value.Length > 0 && "=+-@".Contains(value.[0]) then "'" + value else value
        if safe.IndexOfAny([| ','; '"'; '\n'; '\r' |]) >= 0 then "\"" + safe.Replace("\"", "\"\"") + "\""
        else safe
        

    let toCsv (rows: ReportRow list) : string =
        let header = "Rank,ID,Name,Grades,Average,Letter,Status"
        let line (row: ReportRow) =
            [ row.Rank |> Option.map string |> Option.defaultValue ""
              string row.Student.Id
              row.Student.Name
              row.Student.Grades |> List.map string |> String.concat "; "
              row.Average |> Option.map (sprintf "%.2f") |> Option.defaultValue ""
              row.Letter |> Option.map letterText |> Option.defaultValue ""
              statusText row.Status ]
            |> List.map csvField
            |> String.concat ","
        header :: List.map line rows |> String.concat "\r\n"
