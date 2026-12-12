using System.Data;
using System.Net;
using System.Net.Sockets;
using Microsoft.Data.SqlClient;

namespace University_Attendance_System
{
    // Lab 12/13: async TCP server (multi-client). Students check in over the network,
    // the server writes "Present" for today into AttendanceRecords.
    // Protocol (one text line per message):  CHECKIN|studentId|courseId
    public class AttendanceServerForm : Form
    {
        private sealed class ClientConn
        {
            public TcpClient Tcp = null!;
            public StreamWriter Writer = null!;
            public readonly SemaphoreSlim WriteLock = new SemaphoreSlim(1, 1);
            public string Name = "";
        }

        private readonly NumericUpDown nudPort = new NumericUpDown();
        private readonly Button btnStart = new Button();
        private readonly Button btnStop = new Button();
        private readonly Label lblStatus = new Label();
        private readonly Label lblCount = new Label();
        private readonly ListBox lstLog = new ListBox();
        private readonly TextBox txtBroadcast = new TextBox();
        private readonly Button btnBroadcast = new Button();

        private TcpListener? _listener;
        private CancellationTokenSource? _cts;
        private readonly List<ClientConn> _clients = new List<ClientConn>();
        private readonly object _clientsLock = new object();

        public AttendanceServerForm()
        {
            Text = "Attendance Server (TCP)";
            ClientSize = new Size(620, 440);
            StartPosition = FormStartPosition.CenterParent;

            Controls.Add(new Label { Text = "Port:", Location = new Point(15, 20), AutoSize = true });
            nudPort.Location = new Point(60, 16);
            nudPort.Size = new Size(80, 27);
            nudPort.Minimum = 1024; nudPort.Maximum = 65535; nudPort.Value = 5000;

            btnStart.Text = "Start Server";
            btnStart.Location = new Point(155, 13);
            btnStart.Size = new Size(110, 32);
            btnStart.Click += btnStart_Click;

            btnStop.Text = "Stop Server";
            btnStop.Location = new Point(275, 13);
            btnStop.Size = new Size(110, 32);
            btnStop.Enabled = false;
            btnStop.Click += (s, e) => StopServer();

            lblStatus.Text = "Stopped";
            lblStatus.Location = new Point(400, 20);
            lblStatus.AutoSize = true;

            lblCount.Text = "Clients: 0";
            lblCount.Location = new Point(520, 20);
            lblCount.AutoSize = true;

            lstLog.Location = new Point(15, 60);
            lstLog.Size = new Size(590, 320);
            lstLog.HorizontalScrollbar = true;

            txtBroadcast.Location = new Point(15, 395);
            txtBroadcast.Size = new Size(470, 27);

            btnBroadcast.Text = "Broadcast";
            btnBroadcast.Location = new Point(495, 392);
            btnBroadcast.Size = new Size(110, 32);
            btnBroadcast.Enabled = false;
            btnBroadcast.Click += btnBroadcast_Click;

            Controls.AddRange(new Control[] { nudPort, btnStart, btnStop, lblStatus, lblCount, lstLog, txtBroadcast, btnBroadcast });

            FormClosing += (s, e) => StopServer();
        }

        // ---------- start / accept loop ----------
        private async void btnStart_Click(object? sender, EventArgs e)
        {
            try
            {
                _listener = new TcpListener(IPAddress.Any, (int)nudPort.Value);
                _cts = new CancellationTokenSource();
                _listener.Start();
            }
            catch (SocketException ex)
            {
                MessageBox.Show("Cannot start server:\n" + ex.Message);
                return;
            }

            lblStatus.Text = "Listening";
            btnStart.Enabled = false;
            btnStop.Enabled = true;
            btnBroadcast.Enabled = true;
            nudPort.Enabled = false;
            Log($"Server started on port {(int)nudPort.Value}.");
            foreach (IPAddress ip in Dns.GetHostAddresses(Dns.GetHostName()))
                if (ip.AddressFamily == AddressFamily.InterNetwork)
                    Log($"Clients on other PCs connect to: {ip}");

            await AcceptClientsLoopAsync(_cts.Token);
        }

        private async Task AcceptClientsLoopAsync(CancellationToken token)
        {
            try
            {
                while (!token.IsCancellationRequested)
                {
                    TcpClient tcp = await _listener!.AcceptTcpClientAsync(token);
                    ClientConn conn = new ClientConn
                    {
                        Tcp = tcp,
                        Writer = new StreamWriter(tcp.GetStream()) { AutoFlush = true },
                        Name = tcp.Client.RemoteEndPoint?.ToString() ?? "client"
                    };
                    AddClient(conn);
                    _ = HandleClientAsync(conn, token);   // do NOT await: keep accepting other clients
                }
            }
            catch (OperationCanceledException) { }
            catch (ObjectDisposedException) { }
            catch (SocketException) { }
        }

        // ---------- shared client list (protected by lock) ----------
        private void AddClient(ClientConn c)
        {
            int n;
            lock (_clientsLock) { _clients.Add(c); n = _clients.Count; }
            Log($"Client connected: {c.Name}");
            SetCount(n);
        }

        private void RemoveClient(ClientConn c)
        {
            int n;
            lock (_clientsLock) { _clients.Remove(c); n = _clients.Count; }
            Log($"Client disconnected: {c.Name}");
            SetCount(n);
        }

        // ---------- one client ----------
        private async Task HandleClientAsync(ClientConn c, CancellationToken token)
        {
            try
            {
                using TcpClient tcp = c.Tcp;
                using StreamReader reader = new StreamReader(tcp.GetStream());

                while (!token.IsCancellationRequested)
                {
                    string? line = await reader.ReadLineAsync(token);
                    if (line == null) break;                 // client closed the connection
                    Log($"{c.Name}: {line}");

                    string reply;
                    string[] parts = line.Split('|');
                    if (parts.Length == 3 && parts[0] == "CHECKIN"
                        && int.TryParse(parts[1], out int studentId)
                        && int.TryParse(parts[2], out int courseId))
                    {
                        // DB work on a background thread so the server window never freezes
                        reply = await Task.Run(() => CheckIn(studentId, courseId), token);
                        Log($"Check-in student {studentId}, course {courseId} -> {reply}");
                    }
                    else
                    {
                        reply = "ECHO|Server received: " + line;
                    }

                    await SendAsync(c, reply, token);
                }
            }
            catch (OperationCanceledException) { }
            catch (IOException ex) { Log($"{c.Name} I/O error: {ex.Message}"); }
            catch (Exception ex) { Log($"{c.Name} error: {ex.Message}"); }
            finally
            {
                RemoveClient(c);
            }
        }

        private async Task SendAsync(ClientConn c, string text, CancellationToken token)
        {
            await c.WriteLock.WaitAsync(token);       // one writer at a time per client
            try { await c.Writer.WriteLineAsync(text.AsMemory(), token); }
            finally { c.WriteLock.Release(); }
        }

        // ---------- database: mark student Present for today ----------
        private static string CheckIn(int studentId, int courseId)
        {
            try
            {
                using SqlConnection con = DbHelper.GetConnection();
                con.Open();

                using SqlCommand find = new SqlCommand(
                    "SELECT EnrollmentID FROM Enrollments WHERE StudentID=@S AND CourseID=@C", con);
                find.Parameters.Add("@S", SqlDbType.Int).Value = studentId;
                find.Parameters.Add("@C", SqlDbType.Int).Value = courseId;
                object? enr = find.ExecuteScalar();
                if (enr == null) return "ERROR|Student is not enrolled in this course.";

                using SqlCommand save = new SqlCommand(@"
UPDATE AttendanceRecords SET Status = N'Present'
WHERE EnrollmentID = @E AND AttendanceDate = @D;
IF @@ROWCOUNT = 0
    INSERT INTO AttendanceRecords (EnrollmentID, AttendanceDate, Status) VALUES (@E, @D, N'Present');
INSERT INTO AuditLog (ActionText) VALUES (@T);", con);
                save.Parameters.Add("@E", SqlDbType.Int).Value = Convert.ToInt32(enr);
                save.Parameters.Add("@D", SqlDbType.Date).Value = DateTime.Today;
                save.Parameters.Add("@T", SqlDbType.NVarChar, 200).Value =
                    $"Student {studentId} checked in (network) for course {courseId} on {DateTime.Today:yyyy-MM-dd}";
                save.ExecuteNonQuery();

                return "OK|Attendance recorded: Present.";
            }
            catch (SqlException ex)
            {
                return "ERROR|" + DbHelper.FriendlyError(ex).Replace('\n', ' ');
            }
        }

        // ---------- broadcast to every connected client ----------
        private async void btnBroadcast_Click(object? sender, EventArgs e)
        {
            string text = txtBroadcast.Text.Trim();
            if (text.Length == 0 || _cts == null) return;

            List<ClientConn> snapshot;
            lock (_clientsLock) { snapshot = new List<ClientConn>(_clients); }

            foreach (ClientConn c in snapshot)
            {
                try { await SendAsync(c, "BROADCAST|" + text, _cts.Token); }
                catch (Exception ex) { Log($"Send to {c.Name} failed: {ex.Message}"); }
            }
            Log($"Broadcast: {text}");
            txtBroadcast.Clear();
        }

        // ---------- stop ----------
        private void StopServer()
        {
            if (_cts == null) return;

            _cts.Cancel();
            _listener?.Stop();

            List<ClientConn> snapshot;
            lock (_clientsLock) { snapshot = new List<ClientConn>(_clients); }
            foreach (ClientConn c in snapshot)
            {
                try { c.Tcp.Close(); } catch { }
            }

            _cts.Dispose();
            _cts = null;
            _listener = null;

            if (IsDisposed || Disposing) return;
            lblStatus.Text = "Stopped";
            btnStart.Enabled = true;
            btnStop.Enabled = false;
            btnBroadcast.Enabled = false;
            nudPort.Enabled = true;
            Log("Server stopped.");
        }

        // ---------- thread-safe UI helpers ----------
        private void Log(string message)
        {
            if (IsDisposed || Disposing) return;
            if (lstLog.InvokeRequired)
            {
                try { lstLog.Invoke(new Action(() => Log(message))); } catch (ObjectDisposedException) { }
                return;
            }
            lstLog.Items.Add($"{DateTime.Now:T} - {message}");
            lstLog.TopIndex = lstLog.Items.Count - 1;
        }

        private void SetCount(int n)
        {
            if (IsDisposed || Disposing) return;
            if (lblCount.InvokeRequired)
            {
                try { lblCount.Invoke(new Action(() => SetCount(n))); } catch (ObjectDisposedException) { }
                return;
            }
            lblCount.Text = $"Clients: {n}";
        }
    }
}
