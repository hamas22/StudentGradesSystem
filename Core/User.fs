namespace StudentGradesSystem.Core

type UserRole = Admin | Viewer

type User = { Username: string; Password: string; Role: UserRole }

module UserService =
    let private users = [
        { Username = "admin"; Password = "admin123"; Role = Admin }
        { Username = "viewer"; Password = "viewer123"; Role = Viewer }
    ]

    let login username password =
        users |> List.tryFind (fun user -> user.Username = username && user.Password = password)
