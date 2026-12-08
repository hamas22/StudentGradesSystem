module StudentGradesSystem.Tests

open Xunit
open StudentGradesSystem.Core

let student id name grades = { Id = id; Name = name; Grades = grades }

/// Demo class: a tie, a student exactly on the pass mark, and one without grades.
let demoClass = [
    student 1 "Ahmed" [ 90.0; 95.0 ]   // 92.5  A
    student 2 "Sara"  [ 80.0; 90.0 ]   // 85    A  (tie)
    student 3 "Omar"  [ 85.0; 85.0 ]   // 85    A  (tie)
    student 4 "Mona"  [ 70.0; 80.0 ]   // 75    B
    student 7 "Karim" [ 50.0 ]         // 50    D  At Risk
    student 8 "Hana"  [ 30.0; 45.0 ]   // 37.5  F  Failed
    student 9 "Mostafa" []             // no grades
]

// ---------- Letter grades (pattern matching boundaries) ----------

[<Theory>]
[<InlineData(100.0, "A")>]
[<InlineData(85.0, "A")>]
[<InlineData(84.99, "B")>]
[<InlineData(75.0, "B")>]
[<InlineData(74.99, "C")>]
[<InlineData(65.0, "C")>]
[<InlineData(64.99, "D")>]
[<InlineData(50.0, "D")>]
[<InlineData(49.99, "F")>]
[<InlineData(0.0, "F")>]
let ``letter grade boundaries`` (average: float, expected: string) =
    Assert.Equal(expected, ReportService.toLetter average |> ReportService.letterText)

// ---------- Status ----------

[<Fact>]
let ``status follows the pass mark and the at-risk margin`` () =
    Assert.Equal(NoGrades, ReportService.toStatus None)
    Assert.Equal(Failed, ReportService.toStatus (Some 49.99))
    Assert.Equal(AtRisk, ReportService.toStatus (Some 50.0))
    Assert.Equal(AtRisk, ReportService.toStatus (Some 59.99))
    Assert.Equal(Passed, ReportService.toStatus (Some 60.0))

// ---------- Ranking ----------

[<Fact>]
let ``equal averages share a rank and the next rank is skipped`` () =
    let ranks = ReportService.build demoClass |> List.map (fun r -> r.Student.Id, r.Rank)
    Assert.Equal<(int * int option) list>(
        [ 1, Some 1; 2, Some 2; 3, Some 2; 4, Some 4; 7, Some 5; 8, Some 6; 9, None ],
        ranks)

[<Fact>]
let ``averages that differ only by rounding noise still tie`` () =
    let rows = ReportService.build [ student 1 "X" [ 0.1; 0.2 ]; student 2 "Y" [ 0.15; 0.15 ] ]
    Assert.True(rows |> List.forall (fun r -> r.Rank = Some 1))

[<Fact>]
let ``ranking does not change the original list`` () =
    let before = demoClass
    ReportService.build demoClass |> ignore
    Assert.Equal<Student list>(before, demoClass)

// ---------- Filters (functions as values) ----------

[<Fact>]
let ``follow-up filter returns at-risk and failed students`` () =
    let ids = ReportService.report NeedsFollowUp demoClass |> List.map (fun r -> r.Student.Id)
    Assert.Equal<int list>([ 7; 8 ], ids)

[<Fact>]
let ``letter filter keeps ranks from the whole class`` () =
    let rows = ReportService.report (ByLetter B) demoClass
    Assert.Equal(1, rows.Length)
    Assert.Equal(Some 4, rows.Head.Rank)

[<Theory>]
[<InlineData("all")>]
[<InlineData("FollowUp")>]
[<InlineData(" a ")>]
[<InlineData("nogrades")>]
let ``known filter names parse`` (text: string) =
    Assert.True((ReportService.parseFilter text).IsSome)

[<Fact>]
let ``unknown filter name is rejected`` () =
    Assert.Equal(None, ReportService.parseFilter "xyz")

// ---------- Distribution ----------

[<Fact>]
let ``distribution counts every letter, including zeros`` () =
    let dist = ReportService.build demoClass |> ReportService.distribution
    Assert.Equal<(Letter * int) list>([ A, 3; B, 1; C, 0; D, 1; F, 1 ], dist)

// ---------- CSV ----------

[<Fact>]
let ``csv has a header and one line per row`` () =
    let lines = (ReportService.report All demoClass |> ReportService.toCsv).Split("\r\n")
    Assert.Equal("Rank,ID,Name,Grades,Average,Letter,Status", lines.[0])
    Assert.Equal(demoClass.Length + 1, lines.Length)
    Assert.Equal(",9,Mostafa,,,,No Grades", lines.[lines.Length - 1])

[<Fact>]
let ``csv quotes commas and blocks formulas`` () =
    let csv = ReportService.report All [ student 1 "=SUM(A1), \"x\"" [ 90.0 ] ] |> ReportService.toCsv
    Assert.Contains("\"'=SUM(A1), \"\"x\"\"\"", csv)

// ---------- GradeService.removeGrade (teammate's feature, now compiling) ----------

[<Fact>]
let ``removeGrade deletes only the chosen grade`` () =
    match GradeService.removeGrade 1 2 [ student 1 "A" [ 10.0; 20.0; 30.0 ] ] with
    | Ok [ s ] -> Assert.Equal<float list>([ 10.0; 30.0 ], s.Grades)
    | other -> failwithf "unexpected %A" other

[<Fact>]
let ``removeGrade rejects a bad grade number`` () =
    Assert.Equal(Error "Invalid grade number.", GradeService.removeGrade 1 5 [ student 1 "A" [ 10.0 ] ])
