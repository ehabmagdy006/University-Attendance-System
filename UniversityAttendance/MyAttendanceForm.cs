using System.Data;
using Microsoft.Data.SqlClient;

namespace University_Attendance_System
{
    // Student page: search/filter my attendance by course and status (from the database)
    // + statistics (numbers, bars, donut) for the selected course.
    public partial class MyAttendanceForm : Form
    {
        private DataTable attendanceTable = new DataTable();
        private Font? _boldFont;
        private bool _loading;
        private readonly AttendanceSummaryPanel summary = new();

        public MyAttendanceForm()
        {
            InitializeComponent();
            Gfx.ApplyHeader(panel2, lblnamefilter, lblnamefilter1);
            panel2.Height = 73;

            // layout: filter -> statistics -> table -> back
            ClientSize = new Size(894, 690);
            summary.Location = new Point(44, 220);
            summary.Size = new Size(758, 120);
            Controls.Add(summary);

            MyAttendancegroup.Location = new Point(44, 350);
            MyAttendancegroup.Size = new Size(758, 260);
            attendancedata.Dock = DockStyle.Fill;
            attendancedata.ReadOnly = true;
            attendancedata.AllowUserToAddRows = false;
            attendancedata.AllowUserToDeleteRows = false;
            attendancedata.RowHeadersVisible = false;
            attendancedata.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            attendancedata.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            btnBack.Location = new Point(664, 625);

            btnFilter.Click += btnFilter_Click;
            boxstatus.SelectedIndexChanged += (s, e) => LoadAttendance();
        }

        private void MyAttendanceForm_Load(object sender, EventArgs e)
        {
            _loading = true;
            try
            {
                LoadCourseFilter();

                boxstatus.Items.Clear();
                boxstatus.Items.Add("All");
                boxstatus.Items.Add("Present");
                boxstatus.Items.Add("Absent");
                boxstatus.Items.Add("Late");
                boxstatus.SelectedIndex = 0;
            }
            finally
            {
                _loading = false;
            }

            attendancedata.CellFormatting += attendancedata_CellFormatting;
            LoadAttendance();
        }

        // Only the courses this student is enrolled in.
        private void LoadCourseFilter()
        {
            try
            {
                DataTable courses = DbHelper.GetTable(
                    @"SELECT c.CourseID,
                             c.CourseCode + N' - ' + c.CourseName AS CourseDisplay
                      FROM Enrollments e
                      JOIN Courses c ON c.CourseID = e.CourseID
                      WHERE e.StudentID = @StudentID
                      ORDER BY c.CourseCode",
                    new SqlParameter("@StudentID", SqlDbType.Int) { Value = Session.RelatedId ?? 0 });

                DataRow all = courses.NewRow();
                all["CourseID"] = DBNull.Value;
                all["CourseDisplay"] = "All Courses";
                courses.Rows.InsertAt(all, 0);

                boxcourse.DataSource = null;
                boxcourse.Items.Clear();
                boxcourse.DisplayMember = "CourseDisplay";
                boxcourse.ValueMember = "CourseID";
                boxcourse.DataSource = courses;
                boxcourse.SelectedIndex = 0;
            }
            catch (SqlException ex)
            {
                MessageBox.Show(DbHelper.FriendlyError(ex), "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private int? SelectedCourseId()
        {
            if (boxcourse.SelectedItem is DataRowView drv && drv["CourseID"] is not DBNull)
                return Convert.ToInt32(drv["CourseID"]);
            return null;
        }

        private void LoadAttendance()
        {
            if (_loading) return;

            int studentId = Session.RelatedId ?? 0;
            int? courseId = SelectedCourseId();
            string? status = boxstatus.SelectedItem?.ToString();
            object statusValue = (string.IsNullOrEmpty(status) || status == "All") ? DBNull.Value : status;

            try
            {
                attendanceTable = DbHelper.GetTable(
                    @"SELECT CONVERT(varchar(10), a.AttendanceDate, 23) AS [Date],
                             c.CourseCode + N' - ' + c.CourseName AS Course,
                             a.Status AS Status
                      FROM AttendanceRecords a
                      JOIN Enrollments e ON e.EnrollmentID = a.EnrollmentID
                      JOIN Courses c ON c.CourseID = e.CourseID
                      WHERE e.StudentID = @StudentID
                        AND (@CourseID IS NULL OR e.CourseID = @CourseID)
                        AND (@Status IS NULL OR a.Status = @Status)
                      ORDER BY a.AttendanceDate DESC, c.CourseCode",
                    new SqlParameter("@StudentID", SqlDbType.Int) { Value = studentId },
                    new SqlParameter("@CourseID", SqlDbType.Int) { Value = (object?)courseId ?? DBNull.Value },
                    new SqlParameter("@Status", SqlDbType.NVarChar, 20) { Value = statusValue });

                attendancedata.DataSource = attendanceTable;

                // statistics follow the course filter (not the status filter)
                var (total, attended, absent) = DbHelper.GetAttendanceSummary(studentId, courseId);
                summary.SetData(total, attended, absent, "Total lectures");
            }
            catch (SqlException ex)
            {
                MessageBox.Show(DbHelper.FriendlyError(ex), "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void attendancedata_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || attendancedata.Columns[e.ColumnIndex].Name != "Status") return;

            string status = Convert.ToString(e.Value) ?? "";
            e.CellStyle.ForeColor = status == "Present" ? Color.SeaGreen
                                  : status == "Late" ? Color.DarkOrange
                                  : Color.Firebrick;
            _boldFont ??= new Font(attendancedata.Font, FontStyle.Bold);
            e.CellStyle.Font = _boldFont;
        }

        private void boxcourse_SelectedIndexChanged(object sender, EventArgs e) => LoadAttendance();

        private void btnFilter_Click(object? sender, EventArgs e) => LoadAttendance();

        private void btnBack_Click(object sender, EventArgs e) => Close();
    }
}
