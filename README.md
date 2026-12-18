# Student Grades Management System (F# - PL-3)

A desktop application built with **F#** and **Windows Forms** to manage and analyze student grades.
Built using functional programming: immutable data, first-class functions, pattern matching, `Option` and `Result`.

## Features

- Student database (ID, name, grades) stored as immutable F# records and lists
- Add, edit, and delete students with validation (no duplicate IDs, grades between 0 and 100)
- Per-student average, Passed/Failed status, and letter grade (A-F)
- Class statistics: class average, pass rate, fail rate, highest and lowest grade
- Two roles: **Admin** (full control) and **Viewer** (read-only)
- Data saved to and loaded from `data/students.json`

## Default accounts

- Admin: `admin` / `admin123`
- Viewer: `viewer` / `viewer123`

## How to run

```
cd StudentGradesSystem
dotnet run
```

Requires Windows and the .NET SDK matching `StudentGradesSystem.fsproj`.

## Project structure

```
Models/Domain.fs            Types: User, Student, StudentReport, ClassStatistics
Core/Auth.fs                Login, roles, password hashing, student search
Core/StudentCrud.fs         Add, edit, delete students
Core/StudentStorage.fs      JSON save/load, CSV export
Core/StudentAnalytics.fs    Individual averages, status, letter grade, report
Core/ClassAnalytics.fs      Class-wide statistics
UI/LoginForm.fs             Login screen
UI/AdminForm.fs             Admin dashboard
UI/ViewerForm.fs            Viewer dashboard and reports
Program.fs                  Entry point
```

## Team contributions

- **Aliaa Mohamed**: GitHub repo setup, `Models/Domain.fs`, `UI/ViewerForm.fs`, `Program.fs`, cover sheet
- **Waad Sadek**: `Core/Auth.fs` (login, Admin/Viewer roles with pattern matching, student search)
- **Alaa Kamal**: `Core/StudentCrud.fs` (add and edit students, duplicate ID check)
- **Mouda Anas**: `Core/StudentStorage.fs` (delete student, save/load JSON)
- **Sama Sayed**: `Core/StudentAnalytics.fs` (averages, Passed/Failed status, individual report)
- **Jannah Taha**: `Core/ClassAnalytics.fs` (class average, pass/fail rate, highest/lowest grade)
- **Shaimaa Ahmed**: `UI/LoginForm.fs` and `UI/AdminForm.fs`

## Extra features

- Viewer: class statistics panel, live grade distribution chart, search and status filter, rank and letter grade columns
- What-If grade simulator and required-grade calculator
- Export official transcript (HTML/TXT) with class rank
- Admin: Undo/Redo, CSV import and export, live search, class statistics
- SHA-256 password hashing and show-password option on login