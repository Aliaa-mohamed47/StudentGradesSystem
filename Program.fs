namespace StudentGradesSystem

open System
open System.IO
open System.Windows.Forms

module Program =
    [<EntryPoint; STAThread>]
    let main argv =
        Application.EnableVisualStyles()
        Application.SetCompatibleTextRenderingDefault(false)
        let dataPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data", "students.json")
        use loginForm = new LoginForm(dataPath)
        Application.Run(loginForm)
        0