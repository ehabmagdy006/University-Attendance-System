using System.Data;
using System.Text;

namespace University_Attendance_System
{
    // Lab 11: background work + progress reporting + cancellation + synchronization + thread-safe UI.
    // Exports all attendance records to a CSV file without freezing the window.
    public class AttendanceExportForm : Form
    {
        private readonly ProgressBar progressBar = new ProgressBar();
        private readonly Label lblStatus = new Label();
        private readonly Button btnStart = new Button();
        private readonly Button btnCancel = new Button();

        private CancellationTokenSource? _cts;
        private readonly object _countLock = new object();
        private int _exportedRows;               // shared counter, protected by _countLock

        public AttendanceExportForm()
        {
            Text = "Export Attendance Report";
            ClientSize = new Size(500, 210);
            StartPosition = FormStartPosition.CenterParent;

            lblStatus.Text = "Ready";
            lblStatus.Location = new Point(30, 25);
            lblStatus.AutoSize = true;

            progressBar.Location = new Point(30, 65);
            progressBar.Size = new Size(440, 25);

            btnStart.Text = "Start Export";
            btnStart.Location = new Point(30, 115);
            btnStart.Size = new Size(140, 35);
            btnStart.Click += btnStart_Click;

            btnCancel.Text = "Cancel";
            btnCancel.Location = new Point(185, 115);
            btnCancel.Size = new Size(140, 35);
            btnCancel.Enabled = false;
            btnCancel.Click += (s, e) => _cts?.Cancel();

            Controls.Add(lblStatus);
            Controls.Add(progressBar);
            Controls.Add(btnStart);
            Controls.Add(btnCancel);

            FormClosing += (s, e) => _cts?.Cancel();
        }

        private async void btnStart_Click(object? sender, EventArgs e)
        {
            using SaveFileDialog dlg = new SaveFileDialog
            {
                Filter = "CSV file (*.csv)|*.csv",
                FileName = $"attendance_{DateTime.Now:yyyyMMdd_HHmm}.csv"
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;
            string path = dlg.FileName;

            btnStart.Enabled = false;
            btnCancel.Enabled = true;
            progressBar.Value = 0;
            lblStatus.Text = "Loading data...";
            _exportedRows = 0;
            _cts = new CancellationTokenSource();
            CancellationToken token = _cts.Token;

            // Progress<T> created on the UI thread -> its callback runs on the UI thread (thread-safe).
            IProgress<int> progress = new Progress<int>(p =>
            {
                progressBar.Value = p;
                lblStatus.Text = $"Exporting... {p}%";
            });

            try
            {
                int rows = await Task.Run(() => ExportToCsv(path, progress, token), token);
                lblStatus.Text = $"Completed: {rows} rows saved.";
            }
            catch (OperationCanceledException)
            {
                lblStatus.Text = "Cancelled.";
                try { File.Delete(path); } catch { }
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Failed.";
                MessageBox.Show("Export failed:\n" + ex.Message);
            }
            finally
            {
                btnStart.Enabled = true;
                btnCancel.Enabled = false;
                _cts?.Dispose();
                _cts = null;
            }
        }

        // Runs on a background thread: no UI controls are touched here.
        private int ExportToCsv(string path, IProgress<int> progress, CancellationToken token)
        {
            DataTable table = DbHelper.GetTable(@"
SELECT s.StudentID, s.FullName, c.CourseCode, a.AttendanceDate, a.Status
FROM AttendanceRecords a
JOIN Enrollments e ON e.EnrollmentID = a.EnrollmentID
JOIN Students s ON s.StudentID = e.StudentID
JOIN Courses c ON c.CourseID = e.CourseID
ORDER BY a.AttendanceDate, c.CourseCode, s.StudentID;");

            using StreamWriter writer = new StreamWriter(path, false, new UTF8Encoding(true));
            writer.WriteLine("StudentID,FullName,Course,Date,Status");

            int total = table.Rows.Count;
            foreach (DataRow r in table.Rows)
            {
                token.ThrowIfCancellationRequested();

                writer.WriteLine($"{r["StudentID"]},\"{r["FullName"]}\",{r["CourseCode"]},{((DateTime)r["AttendanceDate"]):yyyy-MM-dd},{r["Status"]}");

                int done;
                lock (_countLock) { done = ++_exportedRows; }

                progress.Report(total == 0 ? 100 : done * 100 / total);
                Thread.Sleep(150);   // simulates a long job so progress/cancel are visible (remove if you want)
            }
            progress.Report(100);
            return total;
        }
    }
}
