namespace StudentGradesSystem

open System
open System.IO
open System.Drawing
open System.Globalization
open System.Windows.Forms
open StudentGradesSystem.Domain

type ViewerForm(currentUser: User, dataFilePath: string) as this =
    inherit Form()

    let mutable loggedOut = false
    let mutable allReports : StudentReport list = []
    let mutable displayedReports : StudentReport list = []
    let mutable currentStats : ClassStatistics =
        { TotalStudents = 0; ClassAverage = 0.0; PassRate = 0.0; FailRate = 0.0; HighestGrade = 0.0; LowestGrade = 0.0 }

    let titleLabel =
        new Label(Text = "Student Grades && Class Analytics (Viewer Dashboard)",
                  ForeColor = Color.White, Font = new Font("Segoe UI", 13.0f, FontStyle.Bold),
                  AutoSize = true, Location = Point(18, 15))
    let logoutButton =
        new Button(Text = "Logout", Size = Size(90, 32), Location = Point(950, 14),
                   BackColor = Color.FromArgb(220, 38, 38), ForeColor = Color.White,
                   FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold))

    let lblTotal = new Label(Location = Point(15, 28), AutoSize = true, Font = new Font("Segoe UI", 10.0f))
    let lblAvg = new Label(Location = Point(15, 58), AutoSize = true, Font = new Font("Segoe UI", 10.0f))
    let lblPass = new Label(Location = Point(210, 28), AutoSize = true, Font = new Font("Segoe UI", 10.0f), ForeColor = Color.FromArgb(22, 101, 52))
    let lblFail = new Label(Location = Point(210, 58), AutoSize = true, Font = new Font("Segoe UI", 10.0f), ForeColor = Color.FromArgb(185, 28, 28))
    let lblHigh = new Label(Location = Point(390, 28), AutoSize = true, Font = new Font("Segoe UI", 10.0f), ForeColor = Color.FromArgb(29, 78, 216))
    let lblLow = new Label(Location = Point(390, 58), AutoSize = true, Font = new Font("Segoe UI", 10.0f), ForeColor = Color.FromArgb(180, 83, 9))

    let chartPanel = new Panel(Location = Point(595, 70), Size = Size(445, 110), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle)

    let searchBox = new TextBox(Location = Point(175, 193), Size = Size(240, 28), Font = new Font("Segoe UI", 10.0f))
    let clearBtn = new Button(Text = "Reset", Location = Point(425, 192), Size = Size(75, 29), BackColor = Color.FromArgb(226, 232, 240), FlatStyle = FlatStyle.Flat)
    let filterBox = new ComboBox(Location = Point(515, 193), Size = Size(150, 28), DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 10.0f))
    let exportBtn =
        new Button(Text = "Export Official Transcript", Location = Point(830, 191), Size = Size(210, 31),
                   BackColor = Color.FromArgb(22, 101, 52), ForeColor = Color.White,
                   Font = new Font("Segoe UI", 9.5f, FontStyle.Bold), FlatStyle = FlatStyle.Flat)

    let grid =
        new DataGridView(Location = Point(20, 232), Size = Size(680, 385), ReadOnly = true,
                         AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                         SelectionMode = DataGridViewSelectionMode.FullRowSelect, MultiSelect = false,
                         AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                         BackgroundColor = Color.White, RowHeadersVisible = false,
                         ColumnHeadersHeight = 34, Font = new Font("Segoe UI", 9.5f))

    let simGroup =
        new GroupBox(Text = "What-If Grade Simulator (Pure Preview)", Location = Point(715, 228), Size = Size(325, 389),
                     Font = new Font("Segoe UI", 10.0f, FontStyle.Bold), ForeColor = Color.FromArgb(30, 58, 138))
    let simStudentLbl =
        new Label(Text = "Selected Student: (Select a row)", Location = Point(15, 32), Size = Size(295, 40),
                  Font = new Font("Segoe UI", 9.5f, FontStyle.Regular), ForeColor = Color.Black)
    let simNextGradeBox = new TextBox(Location = Point(15, 105), Size = Size(180, 28), Font = new Font("Segoe UI", 9.5f), PlaceholderText = "e.g. 95, 88")
    let simCalcBtn =
        new Button(Text = "Simulate", Location = Point(205, 104), Size = Size(100, 29),
                   BackColor = Color.FromArgb(30, 58, 138), ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
                   Font = new Font("Segoe UI", 9.0f, FontStyle.Bold))
    let simTargetBox = new TextBox(Location = Point(15, 175), Size = Size(180, 28), Font = new Font("Segoe UI", 9.5f), PlaceholderText = "e.g. 85.0")
    let simTargetBtn =
        new Button(Text = "Required", Location = Point(205, 174), Size = Size(100, 29),
                   BackColor = Color.FromArgb(13, 148, 136), ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
                   Font = new Font("Segoe UI", 9.0f, FontStyle.Bold))
    let simResultLbl =
        new Label(Text = "Select any student from the table to test hypothetical exam grades without altering saved records.",
                  Location = Point(15, 220), Size = Size(295, 155),
                  Font = new Font("Segoe UI", 9.5f, FontStyle.Regular), ForeColor = Color.FromArgb(51, 65, 85))

    let getSelectedReport () : StudentReport option =
        if grid.SelectedRows.Count = 0 then None
        else
            let id = grid.SelectedRows.[0].Cells.["Id"].Value :?> int
            displayedReports |> List.tryFind (fun r -> r.Student.Id = id)

    let rankOf (report: StudentReport) : int =
        (allReports
         |> List.sortByDescending (fun r -> r.Average)
         |> List.findIndex (fun r -> r.Student.Id = report.Student.Id)) + 1

    let populateGrid (reports: StudentReport list) =
        displayedReports <- reports
        grid.Rows.Clear()
        for r in reports do
            let gradesStr = r.Student.Grades |> List.map (sprintf "%.1f") |> String.concat ", "
            let statusStr = match r.Status with | Passed -> "Passed" | Failed -> "Failed"
            let rowIdx =
                grid.Rows.Add([| box r.Student.Id; box r.Student.Name; box gradesStr
                                 box (sprintf "%.2f" r.Average); box (StudentAnalytics.gradeLetter r.Average)
                                 box (rankOf r); box statusStr |])
            grid.Rows.[rowIdx].DefaultCellStyle.ForeColor <-
                if r.Status = Failed then Color.FromArgb(185, 28, 28) else Color.FromArgb(22, 101, 52)

    let applyFilters () =
        let byText (r: StudentReport) =
            not (List.isEmpty (Auth.searchStudents searchBox.Text [ r.Student ]))
        let byStatus (r: StudentReport) =
            match filterBox.SelectedItem with
            | :? string as s when s = "Passed" -> r.Status = Passed
            | :? string as s when s = "Failed" -> r.Status = Failed
            | _ -> true
        allReports |> List.filter (fun r -> byText r && byStatus r) |> populateGrid

    let buildHtmlTranscript (report: StudentReport) (rank: int) =
        let statusText = match report.Status with | Passed -> "PASSED" | Failed -> "FAILED"
        let statusColor = match report.Status with | Passed -> "#166534" | Failed -> "#b91c1c"
        let gradesRows =
            report.Student.Grades
            |> List.mapi (fun i g -> sprintf "<tr><td>Subject %d</td><td>%.2f</td></tr>" (i + 1) g)
            |> String.concat "\n"
        let nowStr = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
        [ "<!DOCTYPE html>"
          "<html><head><meta charset='utf-8'><title>Official Transcript</title>"
          "<style>"
          "body { font-family: 'Segoe UI', sans-serif; padding: 40px; background: #f8fafc; }"
          ".card { max-width: 650px; margin: auto; background: white; padding: 35px; border-radius: 10px; box-shadow: 0 4px 12px rgba(0,0,0,0.1); border-top: 6px solid #1e3a8a; }"
          "h1 { color: #1e3a8a; margin-bottom: 5px; }"
          ".meta { color: #475569; margin-bottom: 25px; font-size: 14px; }"
          "table { width: 100%; border-collapse: collapse; margin: 20px 0; }"
          "th, td { border: 1px solid #cbd5e1; padding: 10px; text-align: left; }"
          "th { background: #eff6ff; color: #1e3a8a; }"
          ".summary { background: #f1f5f9; padding: 15px; border-radius: 6px; margin-top: 20px; }"
          sprintf ".status { font-weight: bold; color: %s; font-size: 18px; }" statusColor
          "</style></head>"
          "<body><div class='card'>"
          "<h1>Official Student Transcript</h1>"
          sprintf "<div class='meta'>Student Grades Management System • Generated: %s</div>" nowStr
          sprintf "<p><strong>Student Name:</strong> %s</p>" report.Student.Name
          sprintf "<p><strong>Student ID:</strong> %d</p>" report.Student.Id
          sprintf "<p><strong>Class Rank:</strong> #%d out of %d students</p>" rank allReports.Length
          sprintf "<table><tr><th>Course</th><th>Grade</th></tr>%s</table>" gradesRows
          "<div class='summary'>"
          sprintf "<p><strong>Student Average:</strong> %.2f%% (Class Average: %.2f%%)</p>" report.Average currentStats.ClassAverage
          sprintf "<p><strong>Letter Grade:</strong> %s</p>" (StudentAnalytics.gradeLetter report.Average)
          sprintf "<p><strong>Final Academic Status:</strong> <span class='status'>%s</span></p>" statusText
          "</div></div></body></html>" ]
        |> String.concat "\n"

    let exportTranscript (report: StudentReport) (rank: int) =
        use saveDialog =
            new SaveFileDialog(
                Filter = "HTML Official Transcript (*.html)|*.html|Text Report (*.txt)|*.txt",
                FileName = sprintf "Transcript_%d_%s" report.Student.Id (report.Student.Name.Replace(" ", "_"))
            )
        if saveDialog.ShowDialog() = DialogResult.OK then
            let content =
                if saveDialog.FileName.EndsWith(".txt") then
                    StudentAnalytics.studentReportText report.Student
                    + sprintf "\nClass Rank: #%d of %d\nClass Average: %.2f%%" rank allReports.Length currentStats.ClassAverage
                else
                    buildHtmlTranscript report rank
            File.WriteAllText(saveDialog.FileName, content)
            MessageBox.Show("Official transcript exported successfully!", "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information) |> ignore

    let loadData () =
        let students = StudentStorage.loadOrSeed dataFilePath

        allReports <- StudentAnalytics.buildAllReports students
        currentStats <- ClassAnalytics.computeStatistics students

        lblTotal.Text <- sprintf "Total Students: %d" currentStats.TotalStudents
        lblAvg.Text <- sprintf "Class Average: %.2f%%" currentStats.ClassAverage
        lblPass.Text <- sprintf "Pass Rate: %.1f%%" currentStats.PassRate
        lblFail.Text <- sprintf "Fail Rate: %.1f%%" currentStats.FailRate
        lblHigh.Text <- sprintf "Highest Grade: %.2f" currentStats.HighestGrade
        lblLow.Text <- sprintf "Lowest Grade: %.2f" currentStats.LowestGrade

        applyFilters ()
        chartPanel.Invalidate()

    do
        this.Text <- $"Student Grades System - Viewer ({currentUser.Username})"
        let wa = Screen.PrimaryScreen.WorkingArea
        this.Size <- Size(min 1075 wa.Width, min 675 wa.Height)
        this.AutoScroll <- true
        this.AutoScrollMinSize <- Size(1060, 640)
        this.StartPosition <- FormStartPosition.CenterScreen
        this.BackColor <- Color.FromArgb(245, 247, 250)
        this.FormBorderStyle <- FormBorderStyle.FixedSingle
        this.MaximizeBox <- false

        let headerPanel = new Panel(Dock = DockStyle.Top, Height = 58, BackColor = Color.FromArgb(30, 58, 138))
        headerPanel.Controls.AddRange([| titleLabel :> Control; logoutButton |])
        this.Controls.Add(headerPanel)

        let statsGroup =
            new GroupBox(Text = "Class Statistics Summary", Font = new Font("Segoe UI", 10.0f, FontStyle.Bold),
                         ForeColor = Color.FromArgb(30, 58, 138), Location = Point(20, 68), Size = Size(560, 112))
        statsGroup.Controls.AddRange([| lblTotal :> Control; lblAvg; lblPass; lblFail; lblHigh; lblLow |])
        this.Controls.Add(statsGroup)

        chartPanel.Paint.Add(fun e ->
            let g = e.Graphics
            g.Clear(Color.White)
            use titleFont = new Font("Segoe UI", 9.0f, FontStyle.Bold)
            use labelFont = new Font("Segoe UI", 8.5f)
            g.DrawString("Live Grade Distribution (A / B / C / D / F)", titleFont, Brushes.MidnightBlue, 10.0f, 6.0f)

            let countOf (letter: string) =
                allReports
                |> List.filter (fun r -> StudentAnalytics.gradeLetter r.Average = letter)
                |> List.length
            let buckets =
                [ ("A (85+)", countOf "A", Color.FromArgb(22, 101, 52))
                  ("B (75-84)", countOf "B", Color.FromArgb(29, 78, 216))
                  ("C (65-74)", countOf "C", Color.FromArgb(13, 148, 136))
                  ("D (50-64)", countOf "D", Color.FromArgb(217, 119, 6))
                  ("F (<50)", countOf "F", Color.FromArgb(185, 28, 28)) ]
            let maxCount = max 1 (buckets |> List.map (fun (_, c, _) -> c) |> List.max)
            buckets |> List.iteri (fun i (name, count, col) ->
                let x = 20 + i * 84
                let barHeight = int (float count / float maxCount * 52.0)
                let y = 84 - barHeight
                use brush = new SolidBrush(col)
                g.FillRectangle(brush, x, y, 48, barHeight)
                g.DrawString(string count, labelFont, Brushes.Black, float32 (x + 18), float32 (y - 15))
                g.DrawString(name, labelFont, Brushes.DimGray, float32 (x - 2), 88.0f)
            )
        )
        this.Controls.Add(chartPanel)

        let searchLabel = new Label(Text = "Search by ID or Name:", Font = new Font("Segoe UI", 10.0f, FontStyle.Bold), Location = Point(20, 196), AutoSize = true)
        filterBox.Items.AddRange([| box "All"; box "Passed"; box "Failed" |])
        filterBox.SelectedIndex <- 0
        this.Controls.AddRange([| searchLabel :> Control; searchBox; clearBtn; filterBox; exportBtn |])

        grid.Columns.Add("Id", "ID") |> ignore
        grid.Columns.Add("Name", "Student Name") |> ignore
        grid.Columns.Add("Grades", "Grades List") |> ignore
        grid.Columns.Add("Average", "Average") |> ignore
        grid.Columns.Add("Letter", "Grade") |> ignore
        grid.Columns.Add("Rank", "Rank") |> ignore
        grid.Columns.Add("Status", "Status") |> ignore
        grid.Columns.["Id"].FillWeight <- 45.0f
        grid.Columns.["Grades"].FillWeight <- 130.0f
        grid.Columns.["Letter"].FillWeight <- 50.0f
        grid.Columns.["Rank"].FillWeight <- 45.0f
        this.Controls.Add(grid)

        let lblHyp = new Label(Text = "Hypothetical Next Exam Grade(s):", Location = Point(15, 80), AutoSize = true, Font = new Font("Segoe UI", 9.0f), ForeColor = Color.Black)
        let lblTgt = new Label(Text = "Target Desired Average (%):", Location = Point(15, 150), AutoSize = true, Font = new Font("Segoe UI", 9.0f), ForeColor = Color.Black)
        simGroup.Controls.AddRange([| simStudentLbl :> Control; lblHyp; simNextGradeBox; simCalcBtn; lblTgt; simTargetBox; simTargetBtn; simResultLbl |])
        this.Controls.Add(simGroup)

        searchBox.TextChanged.Add(fun _ -> applyFilters ())
        filterBox.SelectedIndexChanged.Add(fun _ -> applyFilters ())

        clearBtn.Click.Add(fun _ ->
            searchBox.Text <- ""
            filterBox.SelectedIndex <- 0
            applyFilters ())

        grid.SelectionChanged.Add(fun _ ->
            match getSelectedReport () with
            | Some r ->
                simStudentLbl.Text <- sprintf "Selected: %s (Current Avg: %.2f%%)" r.Student.Name r.Average
            | None ->
                simStudentLbl.Text <- "Selected Student: (Select a row)"
        )

        simCalcBtn.Click.Add(fun _ ->
            match getSelectedReport () with
            | None -> MessageBox.Show("Select a student from the table first.", "Simulator") |> ignore
            | Some r ->
                let parsed =
                    simNextGradeBox.Text.Split(',')
                    |> Array.choose (fun s ->
                        match Double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture) with
                        | true, v when v >= 0.0 && v <= 100.0 -> Some v
                        | _ -> None)
                    |> Array.toList
                if parsed.IsEmpty then
                    simResultLbl.Text <- "Enter valid numbers between 0 and 100 separated by commas."
                else
                    let simulatedGrades = r.Student.Grades @ parsed
                    let newAvg = StudentAnalytics.calculateAverage simulatedGrades
                    let newStatus = StudentAnalytics.determineStatus newAvg
                    let diff = newAvg - r.Average
                    simResultLbl.ForeColor <- if newStatus = Passed then Color.FromArgb(22, 101, 52) else Color.FromArgb(185, 28, 28)
                    simResultLbl.Text <-
                        sprintf "Simulated Grades: %d exams\nNew Average: %.2f%% (%+.2f%%)\nPredicted Status: %A\n\n(Original database unchanged)"
                            simulatedGrades.Length newAvg diff newStatus
        )

        simTargetBtn.Click.Add(fun _ ->
            match getSelectedReport () with
            | None -> MessageBox.Show("Select a student from the table first.", "Target Calculator") |> ignore
            | Some r ->
                match Double.TryParse(simTargetBox.Text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture) with
                | true, target when target >= 0.0 && target <= 100.0 ->
                    let n = float r.Student.Grades.Length
                    let currentSum = List.sum r.Student.Grades
                    let requiredNext = target * (n + 1.0) - currentSum
                    simResultLbl.ForeColor <- Color.FromArgb(30, 58, 138)
                    if requiredNext > 100.0 then
                        simResultLbl.Text <- sprintf "To reach %.1f%% in 1 exam, you need %.2f%% (over 100%% — needs multiple exams!)." target requiredNext
                    elif requiredNext <= 0.0 then
                        simResultLbl.Text <- sprintf "Already guaranteed! Even 0%% keeps average above %.1f%%." target
                    else
                        simResultLbl.Text <- sprintf "To reach %.1f%% average, you need at least %.2f%% in the next exam." target requiredNext
                | _ -> simResultLbl.Text <- "Enter a valid target average (0 - 100)."
        )

        exportBtn.Click.Add(fun _ ->
            match getSelectedReport () with
            | None -> MessageBox.Show("Please select a student row first!", "No Student Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning) |> ignore
            | Some selectedReport -> exportTranscript selectedReport (rankOf selectedReport)
        )

        logoutButton.Click.Add(fun _ ->
            loggedOut <- true
            this.Close())

        this.Load.Add(fun _ -> loadData ())
        this.Activated.Add(fun _ -> loadData ())

    member _.LoggedOut = loggedOut