namespace StudentGradesSystem.Core

module GradeService =

    let private valid (grade: float) = grade >= 0.0 && grade <= 100.0

    // add grade
    let addGrade (id: int) (grade: float) (students: Student list) : Result<Student list, string> =

        if not (valid grade) then Error "Grade must be between 0 and 100."
        elif students |> List.exists (fun s -> s.Id = id) |> not then Error "Student not found."
        else Ok (students |> List.map (fun s -> if s.Id = id then { s with Grades = s.Grades @ [grade] } else s))

    // editGrade
    let editGrade (id: int) (index: int) (grade: float) (students: Student list) : Result<Student list, string> =
    
        if not (valid grade) then Error "Grade must be between 0 and 100."
    
        else
            match students |> List.tryFind (fun s -> s.Id = id) with
            | None -> Error "Student not found."
            | Some student when index < 1 || index > student.Grades.Length -> Error "Invalid grade number."
            | Some _ ->
                Ok (students |> List.map (fun s ->
                    if s.Id = id then { s with Grades = s.Grades |> List.mapi (fun i old -> if i = index - 1 then grade else old) }
                    else s))
    // average grades
    let average (grades: float list) : float option =
        
        if List.isEmpty grades then None else Some (List.average grades)

    // delete grade
    let removeGrade (id: int) (index: int) (students: Student list) : Result<Student list, string> =
        match students |> List.tryFind (fun s -> s.Id = id) with
        | None -> Error "Student not found."
        | Some student when index < 1 || index > student.Grades.Length -> Error "Invalid grade number."
        | Some _ ->
            Ok (students |> List.map (fun s ->
                if s.Id = id then
                    { s with
                        Grades =
                            s.Grades
                            |> List.indexed
                            |> List.filter (fun (i, _) -> i <> index - 1)
                            |> List.map snd }
                else s))


    // pass or fail based on 50% of degeree
    let isPassingAverage (grades: float list) : bool option =
        average grades |> Option.map (fun avg -> avg >= 50.0)

    let checkStudentStatus (id: int) (students: Student list) : Result<string, string> =
        match students |> List.tryFind (fun s -> s.Id = id) with
        | None -> Error "Student not found."
        | Some student ->
            match average student.Grades with
            | None -> Error "No grades recorded for student."
            | Some avg ->
                if avg >= 50.0 then Ok $"Passed (Average: {avg:F1}%%)"
                else Ok $"Failed (Average: {avg:F1}%%)" 