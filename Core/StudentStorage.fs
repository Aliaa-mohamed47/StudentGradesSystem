namespace StudentGradesSystem

open System
open System.IO
open System.Globalization
open System.Text.Json
open StudentGradesSystem.Domain

module StudentStorage =

    let defaultStudents : Student list =
        [ { Id = 101; Name = "Aliaa Mohamed"; Grades = [ 95.0; 92.0; 98.0 ] }
          { Id = 102; Name = "Waad Sadek"; Grades = [ 88.0; 85.0; 90.0 ] }
          { Id = 103; Name = "Alaa Kamal"; Grades = [ 45.0; 50.0; 42.0 ] }
          { Id = 104; Name = "Sama Sayed"; Grades = [ 78.0; 82.0; 80.0 ] } ]

    let saveStudents (filePath: string) (students: Student list) : Result<unit, string> =
        try
            let options = JsonSerializerOptions(WriteIndented = true)
            let json = JsonSerializer.Serialize(students, options)
            File.WriteAllText(filePath, json)
            Ok ()
        with
        | ex -> Error $"Failed to save students data: {ex.Message}"

    let loadStudents (filePath: string) : Result<Student list, string> =
        try
            if not (File.Exists(filePath)) then
                Ok []
            else
                let json = File.ReadAllText(filePath)
                if String.IsNullOrWhiteSpace(json) then
                    Ok []
                else
                    let students = JsonSerializer.Deserialize<Student list>(json)
                    Ok students
        with
        | ex -> Error $"Failed to load students data: {ex.Message}"

    /// Sample data is used only when the file does not exist yet.
    let loadOrSeed (filePath: string) : Student list =
        if not (File.Exists filePath) then defaultStudents
        else
            match loadStudents filePath with
            | Ok list -> list
            | Error _ -> defaultStudents

    /// Same format the CSV import understands: Id,Name,g1;g2;g3
    let exportCsv (filePath: string) (students: Student list) : Result<unit, string> =
        try
            let lines =
                students
                |> List.map (fun s ->
                    let grades =
                        s.Grades
                        |> List.map (fun g -> g.ToString(CultureInfo.InvariantCulture))
                        |> String.concat ";"
                    sprintf "%d,%s,%s" s.Id (s.Name.Replace(",", " ")) grades)
            File.WriteAllLines(filePath, "Id,Name,Grades" :: lines)
            Ok ()
        with
        | ex -> Error $"Failed to export students: {ex.Message}"