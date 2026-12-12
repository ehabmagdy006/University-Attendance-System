namespace University_Attendance_System
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            // last line of defence: an unexpected error shows a message instead of crashing the app
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
                MessageBox.Show("Unexpected error:\n" + e.Exception.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                MessageBox.Show("Unexpected error:\n" + (e.ExceptionObject as Exception)?.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);

            // find SQL Server and create the database/tables if they do not exist yet
            if (!DbSetup.Initialize(out string error))
            {
                MessageBox.Show(error, "Database connection", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            Nav.Open(new LoginForm());
            Application.Run(new ApplicationContext());
        }
    }
}
