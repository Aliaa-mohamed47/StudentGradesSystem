namespace StudentGradesSystem

open System
open System.IO
open System.Drawing
open System.Globalization
open System.Windows.Forms
open StudentGradesSystem.Domain

type AdminForm(currentUser: User, dataFilePath: string) as this =
    inherit Form()

    let mutable isLoading = false
    let mutable loggedOut = false

    // Immutable State + Functional Undo/Redo History Stacks
    let mutable currentStudents : Student list = []
    let mutable undoStack : Student list list = []
    let mutable redoStack : Student list list = []

    let grid =
        new DataGridView(Dock = DockStyle.Fill, ReadOnly = true, AllowUserToAddRows = false,
                         AllowUserToDeleteRows = false, MultiSelect = false, RowHeadersVisible = false,
                         SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                         AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                         BackgroundColor = Color.White)

    let searchBox = new TextBox(Width = 220, PlaceholderText = "Search by name or ID...")
    let undoButton = new Button(Text = "Undo", AutoSize = true, Enabled = false, BackColor = Color.FromArgb(226, 232, 240), FlatStyle = FlatStyle.Flat)
    let redoButton = new Button(Text = "Redo", AutoSize = true, Enabled = false, BackColor = Color.FromArgb(226, 232, 240), FlatStyle = FlatStyle.Flat)
    let importCsvButton = new Button(Text = "Import CSV", AutoSize = true, BackColor = Color.Teal, ForeColor = Color.White, FlatStyle = FlatStyle.Flat)
    let exportCsvButton = new Button(Text = "Export CSV", AutoSize = true, BackColor = Color.Teal, ForeColor = Color.White, FlatStyle = FlatStyle.Flat)
    let statsButton = new Button(Text = "Statistics", AutoSize = true, BackColor = Color.SteelBlue, ForeColor = Color.White, FlatStyle = FlatStyle.Flat)
    let logoutButton = new Button(Text = "Logout", AutoSize = true)

    let idBox = new TextBox(Dock = DockStyle.Top)
    let nameBox = new TextBox(Dock = DockStyle.Top)
    let gradesBox = new TextBox(Dock = DockStyle.Top, PlaceholderText = "e.g. 80, 92.5, 74")

    let makeButton (text: string) (color: Color) =
        new Button(Text = text, Dock = DockStyle.Top, Height = 36, FlatStyle = FlatStyle.Flat,
                   BackColor = color, ForeColor = Color.White)

    let addButton = makeButton "Add" Color.SeaGreen
    let updateButton = makeButton "Update" Color.SteelBlue
    let deleteButton = makeButton "Delete" Color.Firebrick
    let clearButton = makeButton "Clear" Color.Gray

    let showError (message: string) =
        MessageBox.Show(message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning) |> ignore

    let formatGrades (grades: float list) =
        grades |> List.map (fun g -> g.ToString(CultureInfo.InvariantCulture)) |> String.concat ", "

    let parseGrade (text: string) =
        match Double.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture) with
        | true, g when g >= 0.0 && g <= 100.0 -> Some g
        | _ -> None

    let readInput () : Result<Student, string> =
        match Int32.TryParse(idBox.Text.Trim()) with
        | true, id when id > 0 ->
            if String.IsNullOrWhiteSpace nameBox.Text then Error "Name is required."
            else
                let parsed = gradesBox.Text.Split(',') |> Array.toList |> List.map parseGrade
                if parsed |> List.forall Option.isSome then
                    Ok { Id = id; Name = nameBox.Text.Trim(); Grades = parsed |> List.choose (fun g -> g) }
                else Error "Grades must be numbers from 0 to 100, separated by commas."
        | _ -> Error "ID must be a positive whole number."

    let clearInputs () =
        grid.ClearSelection()
        idBox.Clear()
        nameBox.Clear()
        gradesBox.Clear()
        idBox.ReadOnly <- false
        updateButton.Enabled <- false
        deleteButton.Enabled <- false

    /// Saves the current list to the JSON file (shows an error if it fails).
    let persist () =
        Directory.CreateDirectory(Path.GetDirectoryName(dataFilePath)) |> ignore
        match StudentStorage.saveStudents dataFilePath currentStudents with
        | Ok () -> ()
        | Error msg -> showError msg

    /// Redraws the table only (used by the search box). No saving, no clearing the inputs.
    let refreshGrid () =
        undoButton.Enabled <- not undoStack.IsEmpty
        redoButton.Enabled <- not redoStack.IsEmpty
        isLoading <- true
        grid.Rows.Clear()
        currentStudents
        |> List.sortBy (fun s -> s.Id)
        |> Auth.searchStudents searchBox.Text
        |> List.iter (fun s ->
            let avg = StudentAnalytics.calculateAverage s.Grades
            grid.Rows.Add([| box s.Id; box s.Name; box (formatGrades s.Grades); box (avg.ToString("F2")) |]) |> ignore)
        isLoading <- false
        grid.ClearSelection()

    let persistAndRefresh () =
        persist ()
        refreshGrid ()
        clearInputs ()

    let commitNewState (newStudents: Student list) =
        undoStack <- currentStudents :: undoStack
        redoStack <- []
        currentStudents <- newStudents
        persistAndRefresh ()

    let fillFromSelection () =
        if not isLoading && grid.SelectedRows.Count > 0 then
            let id = grid.SelectedRows.[0].Cells.["Id"].Value :?> int
            currentStudents
            |> List.tryFind (fun s -> s.Id = id)
            |> Option.iter (fun s ->
                idBox.Text <- string s.Id
                nameBox.Text <- s.Name
                gradesBox.Text <- formatGrades s.Grades
                idBox.ReadOnly <- true
                updateButton.Enabled <- true
                deleteButton.Enabled <- true)

    let applyCrud (operation: Student -> Student list -> Result<Student list, string>) =
        match readInput () with
        | Ok student ->
            match operation student currentStudents with
            | Ok updated -> commitNewState updated
            | Error msg -> showError msg
        | Error msg -> showError msg

    let deleteSelected () =
        match Int32.TryParse idBox.Text with
        | true, id ->
            let answer = MessageBox.Show($"Delete student '{nameBox.Text}'?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question)
            if answer = DialogResult.Yes then
                match StudentCrud.deleteStudent id currentStudents with
                | Ok updated -> commitNewState updated
                | Error msg -> showError msg
        | _ -> showError "Select a student first."

    // Functional pipeline for bulk CSV import (supports both ';' and ',' between grades)
    let importCsv () =
        use dlg = new OpenFileDialog(Filter = "CSV Files (*.csv)|*.csv|All Files (*.*)|*.*")
        if dlg.ShowDialog() = DialogResult.OK then
            let imported =
                File.ReadAllLines(dlg.FileName)
                |> Array.choose (fun line ->
                    let parts = line.Split(',')
                    if parts.Length >= 3 then
                        match Int32.TryParse(parts.[0].Trim()) with
                        | true, id when id > 0 ->
                            let name = parts.[1].Trim()
                            let rawGrades =
                                if parts.Length > 3 then
                                    parts.[2..] |> String.concat ";"
                                else
                                    parts.[2]
                            let grades =
                                rawGrades.Split([| ';'; ' ' |], StringSplitOptions.RemoveEmptyEntries)
                                |> Array.choose parseGrade
                                |> Array.toList
                            if not (String.IsNullOrWhiteSpace name) && not grades.IsEmpty then
                                Some { Id = id; Name = name; Grades = grades }
                            else None
                        | _ -> None
                    else None)
                |> Array.toList

            let merged =
                imported
                |> List.fold (fun acc st ->
                    match StudentCrud.addStudent st acc with
                    | Ok next -> next
                    | Error _ -> acc) currentStudents

            let addedCount = merged.Length - currentStudents.Length
            if addedCount > 0 then
                commitNewState merged
                MessageBox.Show($"Successfully imported {addedCount} new students!", "CSV Import") |> ignore
            else
                showError "No new students imported (check that IDs are new and format is: ID,Name,85,90,78)."

    do
        this.SuspendLayout()
        this.AutoScaleDimensions <- SizeF(96.0f, 96.0f)
        this.AutoScaleMode <- AutoScaleMode.Dpi
        this.Text <- $"Admin Dashboard - {currentUser.Username}"
        this.Font <- new Font("Segoe UI", 10.0f)
        this.ClientSize <- Size(960, 560)
        this.MinimumSize <- Size(820, 520)
        this.StartPosition <- FormStartPosition.CenterScreen

        for name, header, weight in
            [ "Id", "ID", 12.0f; "Name", "Name", 35.0f; "Grades", "Grades", 38.0f; "Average", "Average", 15.0f ] do
            let index = grid.Columns.Add(name, header)
            grid.Columns.[index].FillWeight <- weight

        let topBar = new FlowLayoutPanel(Dock = DockStyle.Top, Height = 50, Padding = Padding(10))
        topBar.Controls.AddRange([| searchBox :> Control; undoButton; redoButton; importCsvButton; exportCsvButton; statsButton; logoutButton |])

        let side = new TableLayoutPanel(Dock = DockStyle.Right, Width = 280, ColumnCount = 1, Padding = Padding(12), AutoScroll = true)
        side.ColumnStyles.Add(ColumnStyle(SizeType.Percent, 100.0f)) |> ignore
        let makeLabel (text: string) = new Label(Text = text, AutoSize = true, Margin = Padding(3, 8, 3, 2))

        [ makeLabel "Student ID" :> Control; idBox
          makeLabel "Name"; nameBox
          makeLabel "Grades (comma separated)"; gradesBox
          addButton; updateButton; deleteButton; clearButton ]
        |> List.iter side.Controls.Add

        this.Controls.AddRange([| grid :> Control; side; topBar |])

        addButton.Click.Add(fun _ ->
            if idBox.ReadOnly then showError "Press Clear before adding a new student."
            else applyCrud StudentCrud.addStudent)
        updateButton.Click.Add(fun _ -> applyCrud StudentCrud.editStudent)
        deleteButton.Click.Add(fun _ -> deleteSelected ())
        clearButton.Click.Add(fun _ -> clearInputs ())
        importCsvButton.Click.Add(fun _ -> importCsv ())

        exportCsvButton.Click.Add(fun _ ->
            use dlg = new SaveFileDialog(Filter = "CSV Files (*.csv)|*.csv", FileName = "students.csv")
            if dlg.ShowDialog() = DialogResult.OK then
                match StudentStorage.exportCsv dlg.FileName currentStudents with
                | Ok () -> MessageBox.Show("Students exported successfully!", "Export CSV") |> ignore
                | Error msg -> showError msg)

        statsButton.Click.Add(fun _ ->
            MessageBox.Show(ClassAnalytics.classReportText currentStudents, "Class Statistics") |> ignore)

        undoButton.Click.Add(fun _ ->
            match undoStack with
            | prev :: rest ->
                redoStack <- currentStudents :: redoStack
                undoStack <- rest
                currentStudents <- prev
                persistAndRefresh ()
            | [] -> ())

        redoButton.Click.Add(fun _ ->
            match redoStack with
            | next :: rest ->
                undoStack <- currentStudents :: undoStack
                redoStack <- rest
                currentStudents <- next
                persistAndRefresh ()
            | [] -> ())

        searchBox.TextChanged.Add(fun _ -> refreshGrid ())
        grid.SelectionChanged.Add(fun _ -> fillFromSelection ())
        logoutButton.Click.Add(fun _ ->
            loggedOut <- true
            this.Close())

        this.Load.Add(fun _ ->
            currentStudents <- StudentStorage.loadOrSeed dataFilePath
            persistAndRefresh ())
        this.Shown.Add(fun _ -> clearInputs ())
        this.ResumeLayout(false)

    member _.LoggedOut = loggedOut