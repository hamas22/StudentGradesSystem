namespace StudentGradesSystem.Core

module StatisticsService =
    let passMark = 50.0

    let classAverage (students: Student list) : float option =
        let grades = students |> List.collect (fun s -> s.Grades)
        if List.isEmpty grades then None else Some (List.average grades)

    let passFailCounts (students: Student list) : int * int =
        let averages = students |> List.choose (fun s -> GradeService.average s.Grades)
        let passed = averages |> List.filter (fun avg -> avg >= passMark) |> List.length
        let failed = averages.Length - passed
        passed, failed

    let passFailRates (students: Student list) : float * float =
        let passed, failed = passFailCounts students
        let total = passed + failed
        if total = 0 then 0.0, 0.0
        else float passed * 100.0 / float total, float failed * 100.0 / float total

    let highestAndLowest (students: Student list) : float option * float option =
        let grades = students |> List.collect (fun s -> s.Grades)
        if List.isEmpty grades then None, None else Some (List.max grades), Some (List.min grades)
