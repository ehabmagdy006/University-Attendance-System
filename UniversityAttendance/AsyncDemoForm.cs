using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace University_Attendance_System
{
    public class AsyncDemoForm : Form
    {
        private readonly ProgressBar progressBar = new ProgressBar();
        private readonly Label lblStatus = new Label();
        private readonly Button btnStart = new Button();

        public AsyncDemoForm()
        {
            Text = "Async Programming Demo";
            ClientSize = new Size(500, 200);
            StartPosition = FormStartPosition.CenterParent;

            lblStatus.Text = "Ready";
            lblStatus.Location = new Point(30, 30);
            lblStatus.AutoSize = true;

            progressBar.Location = new Point(30, 70);
            progressBar.Size = new Size(440, 25);

            btnStart.Text = "Start Process";
            btnStart.Location = new Point(30, 120);
            btnStart.Size = new Size(140, 35);
            btnStart.Click += btnStart_Click;

            Controls.Add(lblStatus);
            Controls.Add(progressBar);
            Controls.Add(btnStart);
        }

        private async void btnStart_Click(object sender, EventArgs e)
        {
            btnStart.Enabled = false;
            progressBar.Value = 0;
            lblStatus.Text = "Processing...";

            IProgress<int> progress = new Progress<int>(value => progressBar.Value = value);

            await Task.Run(() =>
            {
                for (int i = 1; i <= 100; i++)
                {
                    Thread.Sleep(30);
                    progress.Report(i);
                }
            });

            lblStatus.Text = "Completed";
            btnStart.Enabled = true;
        }
    }
}
