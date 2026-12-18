namespace StudentGradesSystem
open StudentGradesSystem.Domain

module StudentCrud =

    let private validateStudent (student: Student) : Result<Student, string> =
        if student.Id <= 0 then
            Error "Student ID must be greater than 0."
        elif System.String.IsNullOrWhiteSpace(student.Name) then
            Error "Student name cannot be empty."
        elif List.isEmpty student.Grades then
            Error "Student must have at least one grade."
        elif student.Grades |> List.exists (fun g -> g < 0.0 || g > 100.0) then
            Error "All grades must be between 0 and 100."
        else
            Ok student

    let addStudent (newStudent: Student) (students: Student list) : Result<Student list, string> =
        match validateStudent newStudent with
        | Error msg -> Error msg
        | Ok validStudent ->
            let idExists =
                students |> List.exists (fun s -> s.Id = validStudent.Id)

            if idExists then
                Error $"Student with ID {validStudent.Id} already exists."
            else
                Ok (students @ [validStudent])

    let editStudent (updatedStudent: Student) (students: Student list) : Result<Student list, string> =
        match validateStudent updatedStudent with
        | Error msg -> Error msg
        | Ok validStudent ->
            let isstudentexist =
                students |> List.exists (fun s -> s.Id = validStudent.Id)

            if isstudentexist then
                let updatedList =
                    students
                    |> List.map (fun s ->
                        if s.Id = validStudent.Id then
                            { s with Name = validStudent.Name; Grades = validStudent.Grades }
                        else
                            s)
                Ok updatedList
            else
                Error $"Student with ID {validStudent.Id} was not found."

    let deleteStudent (studentId: int) (students: Student list) : Result<Student list, string> =
        match students |> List.exists (fun s -> s.Id = studentId) with
        | false -> Error $"Student with ID {studentId} was not found."
        | true -> Ok (students |> List.filter (fun s -> s.Id <> studentId))