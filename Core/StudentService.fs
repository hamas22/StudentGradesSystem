namespace StudentGradesSystem.Core

module StudentService =
    let add student students =
        if students |> List.exists (fun s -> s.Id = student.Id) then Error "A student with this ID already exists."
        elif System.String.IsNullOrWhiteSpace student.Name then Error "Student name cannot be empty."
        else Ok (student :: students)

    let update id name students =
        if System.String.IsNullOrWhiteSpace name then Error "Student name cannot be empty."
        elif students |> List.exists (fun s -> s.Id = id) |> not then Error "Student not found."
        else Ok (students |> List.map (fun s -> if s.Id = id then { s with Name = name } else s))

    let remove id students =
        if students |> List.exists (fun s -> s.Id = id) |> not then Error "Student not found."
        else Ok (students |> List.filter (fun s -> s.Id <> id))

    let find id students = students |> List.tryFind (fun s -> s.Id = id)

    let searchStudents (query: string) (students: Student list) =
        if System.String.IsNullOrWhiteSpace query then
            []
        else
            let text = query.Trim()
            let parsedAverage =
                match System.Double.TryParse(
                    text,
                    System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture
                ) with
                | true, value -> Some value
                | _ -> None

            students
            |> List.filter (fun s ->
                let nameMatches =
                    s.Name.Contains(text, System.StringComparison.OrdinalIgnoreCase)

                let averageMatches =
                    match parsedAverage, s.Grades with
                    | Some target, (_ :: _) ->
                        abs (List.average s.Grades - target) < 0.01
                    | _ -> false

                nameMatches || averageMatches)

