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
