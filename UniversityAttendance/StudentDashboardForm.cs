namespace University_Attendance_System
{
    public partial class StudentDashboardForm : Form
    {
        public StudentDashboardForm()
        {
            InitializeComponent();
            Gfx.ApplyHeader(panel1, lblnamedashboard, lblnamedashboard1);
            panel1.Height = 73;

            // ID search box removed: the student only sees his own data (from Session).
            txtrole.Visible = false;
            lblrole.Visible = false;
            studentdashboardgroup.Height = 70;

            // Statistics are merged into the attendance page: one button only.
            btnMyStatistics.Visible = false;
            btnMyAttendance.Text = "My Attendance / Statistics";
            btnMyAttendance.Left = (menugroup.Width - btnMyAttendance.Width) / 2;

            // Network: student connects to the doctor's TCP server to check in.
            var btnLive = new Button
            {
                Text = "Live Check-in (Network)",
                Font = new Font("Segoe UI", 10.2F, FontStyle.Bold),
                ForeColor = SystemColors.Highlight,
                Location = new Point(45, 490),
                Size = new Size(737, 50),
                UseVisualStyleBackColor = true
            };
            btnLive.Click += (s, e) => Nav.Push(this, new AttendanceClientForm());
            Controls.Add(btnLive);
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            Nav.Logout(this);
        }

        private void btnMyStatistics_Click(object sender, EventArgs e)
        {
            Nav.Push(this, new MyAttendanceForm());
        }

        private void BtnMyAttendance_Click(object sender, EventArgs e)
        {
            Nav.Push(this, new MyAttendanceForm());
        }
    }
}
