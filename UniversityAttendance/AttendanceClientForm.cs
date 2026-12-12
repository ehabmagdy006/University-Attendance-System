using System.Data;
using System.Net.Sockets;

namespace University_Attendance_System
{
    // Lab 12/13: async TCP client for the student. Connects to the doctor's server,
    // sends CHECKIN for the chosen course and receives replies/broadcasts continuously.
    public class AttendanceClientForm : Form
    {
        private readonly TextBox txtHost = new TextBox();
        private readonly NumericUpDown nudPort = new NumericUpDown();
        private readonly Button btnConnect = new Button();
        private readonly Button btnDisconnect = new Button();
        private readonly Label lblStatus = new Label();
        private readonly ComboBox cmbCourse = new ComboBox();
        private readonly Button btnCheckIn = new Button();
        private readonly TextBox txtMessage = new TextBox();
        private readonly Button btnSend = new Button();
        private readonly ListBox lstMessages = new ListBox();

        private TcpClient? _client;
        private StreamWriter? _writer;
        private CancellationTokenSource? _receiveCts;

        public AttendanceClientForm()
        {
            Text = "Live Check-in (TCP Client)";
            ClientSize = new Size(560, 440);
            StartPosition = FormStartPosition.CenterParent;

            Controls.Add(new Label { Text = "Host:", Location = new Point(15, 20), AutoSize = true });
            txtHost.Text = "127.0.0.1";
            txtHost.Location = new Point(60, 16);
            txtHost.Size = new Size(120, 27);

            Controls.Add(new Label { Text = "Port:", Location = new Point(195, 20), AutoSize = true });
            nudPort.Location = new Point(240, 16);
            nudPort.Size = new Size(80, 27);
            nudPort.Minimum = 1024; nudPort.Maximum = 65535; nudPort.Value = 5000;

            btnConnect.Text = "Connect";
            btnConnect.Location = new Point(335, 13);
            btnConnect.Size = new Size(95, 32);
            btnConnect.Click += btnConnect_Click;

            btnDisconnect.Text = "Disconnect";
            btnDisconnect.Location = new Point(440, 13);
            btnDisconnect.Size = new Size(95, 32);
            btnDisconnect.Enabled = false;
            btnDisconnect.Click += (s, e) => DisconnectClient();

            lblStatus.Text = "Disconnected";
            lblStatus.Location = new Point(15, 58);
            lblStatus.AutoSize = true;

            Controls.Add(new Label { Text = "Course:", Location = new Point(15, 92), AutoSize = true });
            cmbCourse.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbCourse.Location = new Point(75, 88);
            cmbCourse.Size = new Size(250, 28);

            btnCheckIn.Text = "Check In";
            btnCheckIn.Location = new Point(340, 85);
            btnCheckIn.Size = new Size(195, 34);
            btnCheckIn.Enabled = false;
            btnCheckIn.Click += btnCheckIn_Click;

            lstMessages.Location = new Point(15, 135);
            lstMessages.Size = new Size(530, 255);
            lstMessages.HorizontalScrollbar = true;

            txtMessage.Location = new Point(15, 400);
            txtMessage.Size = new Size(420, 27);

            btnSend.Text = "Send";
            btnSend.Location = new Point(445, 397);
            btnSend.Size = new Size(100, 32);
            btnSend.Enabled = false;
            btnSend.Click += btnSend_Click;

            Controls.AddRange(new Control[] { txtHost, nudPort, btnConnect, btnDisconnect, lblStatus,
                                              cmbCourse, btnCheckIn, lstMessages, txtMessage, btnSend });

            LoadCourses();
            FormClosing += (s, e) => DisconnectClient();
        }

        private void LoadCourses()
        {
            try
            {
                DataTable t = DbHelper.GetTable(@"
SELECT c.CourseID, c.CourseCode + N' - ' + c.CourseName AS Title
FROM Enrollments e JOIN Courses c ON c.CourseID = e.CourseID
WHERE e.StudentID = @S ORDER BY c.CourseCode;",
                    new Microsoft.Data.SqlClient.SqlParameter("@S", SqlDbType.Int) { Value = Session.RelatedId ?? 0 });

                cmbCourse.DataSource = t;
                cmbCourse.DisplayMember = "Title";
                cmbCourse.ValueMember = "CourseID";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not load courses:\n" + ex.Message);
            }
        }

        // ---------- connect ----------
        private async void btnConnect_Click(object? sender, EventArgs e)
        {
            btnConnect.Enabled = false;
            lblStatus.Text = "Connecting...";
            try
            {
                _client = new TcpClient();
                await _client.ConnectAsync(txtHost.Text.Trim(), (int)nudPort.Value);   // UI stays responsive
                _writer = new StreamWriter(_client.GetStream()) { AutoFlush = true };
                _receiveCts = new CancellationTokenSource();

                lblStatus.Text = "Connected";
                btnDisconnect.Enabled = true;
                btnCheckIn.Enabled = true;
                btnSend.Enabled = true;
                _ = ReceiveLoopAsync(_client, _receiveCts.Token);
            }
            catch (SocketException ex)
            {
                MessageBox.Show("Connection failed:\n" + ex.Message);
                DisconnectClient();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error:\n" + ex.Message);
                DisconnectClient();
            }
        }

        // ---------- continuous receive ----------
        private async Task ReceiveLoopAsync(TcpClient client, CancellationToken token)
        {
            try
            {
                using StreamReader reader = new StreamReader(client.GetStream());
                while (!token.IsCancellationRequested)
                {
                    string? line = await reader.ReadLineAsync(token);
                    if (line == null)
                    {
                        AddMessage("Server closed the connection.");
                        break;
                    }
                    AddMessage("Server: " + line);
                }
            }
            catch (OperationCanceledException) { }
            catch (IOException ex) { AddMessage("Connection lost: " + ex.Message); }
            catch (ObjectDisposedException) { }
            finally
            {
                if (!token.IsCancellationRequested) DisconnectClient();
            }
        }

        // ---------- send ----------
        private async void btnCheckIn_Click(object? sender, EventArgs e)
        {
            if (cmbCourse.SelectedValue == null) return;
            await SendLineAsync($"CHECKIN|{Session.RelatedId ?? 0}|{cmbCourse.SelectedValue}");
        }

        private async void btnSend_Click(object? sender, EventArgs e)
        {
            string text = txtMessage.Text.Trim();
            if (text.Length == 0) return;
            if (await SendLineAsync(text.Replace('\n', ' '))) txtMessage.Clear();
        }

        private async Task<bool> SendLineAsync(string text)
        {
            if (_writer == null) return false;
            try
            {
                await _writer.WriteLineAsync(text);
                AddMessage("Me: " + text);
                return true;
            }
            catch (IOException ex)
            {
                MessageBox.Show("Send failed:\n" + ex.Message);
                DisconnectClient();
                return false;
            }
            catch (ObjectDisposedException)
            {
                DisconnectClient();
                return false;
            }
        }

        // ---------- disconnect / cleanup ----------
        private void DisconnectClient()
        {
            if (IsDisposed || Disposing) return;
            if (InvokeRequired)
            {
                try { Invoke(new Action(DisconnectClient)); } catch (ObjectDisposedException) { }
                return;
            }

            _receiveCts?.Cancel();
            _receiveCts?.Dispose();
            _receiveCts = null;
            _writer?.Dispose();
            _writer = null;
            _client?.Dispose();
            _client = null;

            btnConnect.Enabled = true;
            btnDisconnect.Enabled = false;
            btnCheckIn.Enabled = false;
            btnSend.Enabled = false;
            lblStatus.Text = "Disconnected";
        }

        private void AddMessage(string message)
        {
            if (IsDisposed || Disposing) return;
            if (lstMessages.InvokeRequired)
            {
                try { lstMessages.Invoke(new Action(() => AddMessage(message))); } catch (ObjectDisposedException) { }
                return;
            }
            lstMessages.Items.Add($"{DateTime.Now:T} - {message}");
            lstMessages.TopIndex = lstMessages.Items.Count - 1;
        }
    }
}
