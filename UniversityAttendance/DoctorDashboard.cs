namespace University_Attendance_System
{
    public partial class DoctorDashboard : Form
    {
        public DoctorDashboard()
        {
            InitializeComponent();
            Gfx.ApplyHeader(panel1, label4, label3);
            panel1.Height = 73;
            button1.Click += (s, e) => Nav.Logout(this);

            // "My Students" page removed -> this card is now the course search page.
            label5.Text = "My Courses";

            // Statistics are now inside the Mark Attendance page: remove the old card.
            Controls.Remove(panel4);
            panel4.Dispose();

            // Network: doctor runs the TCP attendance server.
            var btnServer = new Button
            {
                Text = "Attendance Server (Live Check-in)",
                Font = new Font("Segoe UI", 10.2F, FontStyle.Bold),
                ForeColor = SystemColors.Highlight,
                Location = new Point(29, 500),
                Size = new Size(819, 60),
                UseVisualStyleBackColor = true
            };
            btnServer.Click += (s, e) => Nav.Push(this, new AttendanceServerForm());
            Controls.Add(btnServer);
        }

        private void linkLabel2_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Nav.Push(this, new DoctorCoursesForm());
        }

        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            Nav.Push(this, new MarkAttendance());
        }

        private void label1_Click(object sender, EventArgs e) { }
        private void label2_Click(object sender, EventArgs e) { }
        private void panel3_Paint(object sender, PaintEventArgs e) { }
        private void Form1_Load(object sender, EventArgs e) { }
    }
}
