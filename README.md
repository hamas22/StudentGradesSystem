# Student Grades Management System (F#)

A cross-platform student grades management application built with F#, ASP.NET Core, HTML, CSS, and JavaScript. The web interface runs locally in Chrome, Edge, or another modern browser on Windows and macOS.

## 1. Prerequisites

- Install the **.NET 11 SDK** (not just the .NET Runtime). The projects target `net11.0`. If `global.json` is included, it requests SDK `11.0.100` with `latestFeature` roll-forward.
- Download the appropriate SDK for your operating system and processor from https://dotnet.microsoft.com/download/dotnet/11.0.
- Install Visual Studio Code (optional) and a modern web browser.

Verify the SDK installation in PowerShell (Windows) or Terminal (macOS):

```bash
dotnet --list-sdks
```

## 2. Open the project

Download or clone the repository, extract it if necessary, and open the project root folder in VS Code using **File > Open Folder**. Open **Terminal > New Terminal**.

Run the following command to check the current folder (works in PowerShell and macOS Terminal):

```bash
ls
```

The project root must contain the `Core` and `GUI.Web` directories. Run all the following commands from that root folder.

## 3. Restore, build, and run

The commands below are the same for **Windows and macOS**.

### Restore dependencies

```bash
dotnet restore GUI.Web/StudentGradesSystem.GUI.Web.fsproj
```

### Build the project

```bash
dotnet build GUI.Web/StudentGradesSystem.GUI.Web.fsproj
```

A successful build reports `Build succeeded.`

### Start the web application

```bash
dotnet run --project GUI.Web/StudentGradesSystem.GUI.Web.fsproj
```

When the terminal reports `Now listening on: http://localhost:5050`, open:

**http://localhost:5050**

If the terminal reports port `5000` instead, open **http://localhost:5000**. Always use the address printed by the running server.

Keep the terminal open while using the application. Press `Ctrl+C` to stop the server.

For subsequent launches, only the `dotnet run` command is normally needed; it restores and builds as necessary.

### Run the unit tests

```bash
dotnet test Tests/StudentGradesSystem.Tests.fsproj
```

## 4. Demo login credentials

| Role | Username | Password | Permissions |
| --- | --- | --- | --- |
| Admin | `admin` | `admin123` | View, add, update and delete students; manage grades and save data. |
| Viewer | `viewer` | `viewer123` | View student records and statistics (read-only). |

## 5. Features

- Student records: add, update, delete, search and view.
- Grade management: add and edit grades from 0 to 100.
- Class statistics: class average, highest and lowest recorded grades, pass/fail counts and rates.
- Role-based access enforced by the ASP.NET Core backend.
- Persistent JSON storage.
- Students may be added without grades; ungraded students are excluded from pass/fail counts.
- Passing threshold: student average of 50 or higher.
- Class results report: letter grade for every student, class ranking (equal averages share a rank), grade distribution, filters (passed, at risk, failed, no grades, follow-up, by letter) and CSV download of the rows shown. Admins and viewers can both read it.

### Letter grades and status

| Average | Letter | Status |
| --- | --- | --- |
| 85 – 100 | A | Passed |
| 75 – 84.99 | B | Passed |
| 65 – 74.99 | C | Passed |
| 60 – 64.99 | D | Passed |
| 50 – 59.99 | D | At Risk (passed, but close to the pass mark) |
| below 50 | F | Failed |
| no grades | — | No Grades (not ranked) |

Report API: `GET /api/report?filter=all` and `GET /api/report.csv?filter=all`. Filters: `all`, `passed`, `atrisk`, `failed`, `nogrades`, `followup`, `a` to `f`.

## 6. Project structure

```text
Core/
    Student.fs
    User.fs
    StudentService.fs
    GradeService.fs
    StatisticsService.fs
    ReportService.fs
    StudentGradesSystem.Core.fsproj
GUI.Web/
    Program.fs
    index.html
    StudentGradesSystem.GUI.Web.fsproj
Tests/
    Tests.fs
    StudentGradesSystem.Tests.fsproj
global.json                    # SDK configuration, if included
README.md
```

`Core` contains the F# models and business logic. `GUI.Web/Program.fs` contains the ASP.NET Core server, API endpoints, session authentication and persistence. `GUI.Web/index.html` contains the browser interface, styling and JavaScript. The HTML is embedded in the compiled Web project. The legacy `GUI.Mac` interface and shell scripts, if present, are not required to run the web application.

## 7. Troubleshooting

### Address already in use

If the server reports `Address already in use`, another process is using the configured port. Open `GUI.Web/Program.fs`, find the `UseUrls` configuration, and change the port to an available port, for example:

```fsharp
builder.WebHost.UseUrls("http://localhost:5050") |> ignore
```

Also update the startup message containing the URL to match. If 5050 is already occupied, choose another free port, such as 5051. Save the file, run the project again, and open the new URL.

### SDK not found or incompatible SDK

Run `dotnet --list-sdks` and install a compatible .NET 11 SDK. Check `global.json`, if present, for the required SDK version.

### Build problems after moving the project

From the project root, run:

```bash
dotnet clean GUI.Web/StudentGradesSystem.GUI.Web.fsproj
dotnet restore GUI.Web/StudentGradesSystem.GUI.Web.fsproj
dotnet build GUI.Web/StudentGradesSystem.GUI.Web.fsproj
```

Then start the application again using the run command in Section 3.

## 8. Data storage

Student records are saved in `StudentGradesSystem/students.json` under the current user's OS ApplicationData directory. On first use without an existing data file, the application starts with an empty student list.

Moving the project on the same computer does not move or delete the saved records. To transfer existing records to another computer, copy the JSON file to the corresponding ApplicationData directory while the application is stopped. The server prints the exact data file path when it starts.

Back up existing data before replacing it. Do not run multiple application instances against the same data file at the same time.

## 9. Usage and security notes

This project is intended for local academic demonstrations. Demo credentials are hardcoded in the original F# Core; do not expose the application publicly or use real sensitive student records without additional security measures.

The web project is designed to run on both Windows and macOS. Startup was observed on macOS, but Windows execution has not been independently verified. Each team member should verify their own environment with the build and run commands above.

