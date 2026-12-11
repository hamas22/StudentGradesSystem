
namespace StudentGradesSystem.Core

module StatisticsService =

    let passMark = 50.0
    let atRiskMark = 60.0

    type StudentStatus =
        | Passed
        | AtRisk
        | Failed
        | NoGrades

    type StudentReport = {
        StudentId: int
        StudentName: string
        Average: float option
        Status: StudentStatus
    }

    let studentAverage (student: Student) : float option =
        GradeService.average student.Grades

    let getStudentStatus (average: float option) : StudentStatus =
        match average with
        | None -> NoGrades
        | Some grade when grade < passMark -> Failed
        | Some grade when grade < atRiskMark -> AtRisk
        | Some _ -> Passed

    let generateStudentReports (students: Student list) : StudentReport list =
        students
        |> List.map (fun student ->
            let average = studentAverage student

            {
                StudentId = student.Id
                StudentName = student.Name
                Average = average
                Status = getStudentStatus average
            }
        )

    let getFailingStudents (students: Student list) =
        students
        |> generateStudentReports
        |> List.filter (fun report -> report.Status = Failed)

    let getAtRiskStudents (students: Student list) =
        students
        |> generateStudentReports
        |> List.filter (fun report -> report.Status = AtRisk)

    let getStudentCount (students: Student list) =
        List.length students

    let getTopStudent (students: Student list) =
        students
        |> generateStudentReports
        |> List.choose (fun report ->
            match report.Average with
            | Some average -> Some (report, average)
            | None -> None
        )
        |> List.sortByDescending snd
        |> List.tryHead
        |> Option.map fst

    let classAverage (students: Student list) : float option =
        let grades = students |> List.collect (fun s -> s.Grades)
        if List.isEmpty grades then None
        else Some (List.average grades)

    let getStatusCounts (students: Student list) =
        let reports = generateStudentReports students

        let passed =
            reports |> List.filter (fun r -> r.Status = Passed) |> List.length

        let atRisk =
            reports |> List.filter (fun r -> r.Status = AtRisk) |> List.length

        let failed =
            reports |> List.filter (fun r -> r.Status = Failed) |> List.length

        let noGrades =
            reports |> List.filter (fun r -> r.Status = NoGrades) |> List.length

        (passed, atRisk, failed, noGrades)

    let passFailCounts (students: Student list) : int * int =
        let passed, atRisk, failed, _ = getStatusCounts students
        passed + atRisk, failed

   
    let passFailRates (students: Student list) : float * float =
        let passed, failed = passFailCounts students
        let total = passed + failed

        if total = 0 then 0.0, 0.0
        else
            float passed * 100.0 / float total,
            float failed * 100.0 / float total

    
    let highestAndLowest (students: Student list) : float option * float option =
        let grades = students |> List.collect (fun s -> s.Grades)

        if List.isEmpty grades then None, None
        else Some (List.max grades), Some (List.min grades)

    
    let getPerformanceDistribution (students: Student list) =
        let passed, atRisk, failed, noGrades = getStatusCounts students

        [
            ("Passed", passed)
            ("At Risk", atRisk)
            ("Failed", failed)
            ("No Grades", noGrades)
        ]
