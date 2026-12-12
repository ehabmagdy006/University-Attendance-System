using System.Data;
using Microsoft.Data.SqlClient;

namespace University_Attendance_System
{
    // Doctor page: search the courses this doctor teaches (from the database)
    // and see the students enrolled in the selected course with their attendance numbers.
    // Built in code, so there is no Designer file for this form.
    public class DoctorCoursesForm : Form
    {
        private readonly Panel panelHeader = new() { Location = new Point(0, 0), Size = new Size(914, 93) };
        private readonly Label lblBrand = new();
        private readonly Label lblRole = new();
        private readonly Button btnBack = new();
        private readonly Label lblTitle = new();
        private readonly Label lblSearch = new();
        private readonly TextBox txtSearch = new();
        private readonly Button btnSearch = new();
        private readonly Button btnClear = new();
        private readonly Label lblStatus = new();
        private readonly DataGridView dgvCourses = new();
        private readonly Label lblStudents = new();
        private readonly DataGridView dgvCourseStudents = new();
        private bool _binding;

        public DoctorCoursesForm()
        {
            Text = "My Courses";
            ClientSize = new Size(914, 673);
            BackColor = SystemColors.ControlLight;
            StartPosition = FormStartPosition.CenterScreen;

            // header
            panelHeader.BackColor = SystemColors.Highlight;
            Gfx.ApplyHeader(panelHeader, lblBrand, lblRole);
            panelHeader.Height = 73;

            lblBrand.AutoSize = true;
            lblBrand.Font = new Font("Segoe UI", 16.2F);
            lblBrand.ForeColor = SystemColors.ControlLight;
            lblBrand.Location = new Point(23, 27);
            lblBrand.Text = "UNIVERSITY | ATTENDANCE SYSTEM";

            lblRole.AutoSize = true;
            lblRole.Font = new Font("Segoe UI", 16.2F);
            lblRole.ForeColor = SystemColors.ControlLight;
            lblRole.Location = new Point(591, 27);
            lblRole.Text = "Doctor";
            Gfx.MakeTransparent(lblBrand, lblRole);

            btnBack.Text = "Back";
            btnBack.BackColor = SystemColors.HighlightText;
            btnBack.ForeColor = SystemColors.ActiveCaptionText;
            btnBack.UseVisualStyleBackColor = false;
            btnBack.Location = new Point(798, 27);
            btnBack.Size = new Size(86, 31);
            btnBack.Click += (s, e) => Close();

            panelHeader.Controls.Add(lblBrand);
            panelHeader.Controls.Add(lblRole);
            panelHeader.Controls.Add(btnBack);

            // title + search row
            lblTitle.Text = "My Courses";
            lblTitle.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
            lblTitle.ForeColor = SystemColors.HotTrack;
            lblTitle.Location = new Point(30, 100);
            lblTitle.Size = new Size(400, 40);

            lblSearch.Text = "Search:";
            lblSearch.Font = new Font("Segoe UI Semibold", 9.75F, FontStyle.Bold);
            lblSearch.ForeColor = SystemColors.ControlDarkDark;
            lblSearch.AutoSize = true;
            lblSearch.Location = new Point(30, 157);

            txtSearch.Location = new Point(100, 152);
            txtSearch.Size = new Size(320, 27);
            txtSearch.PlaceholderText = "Course code or course name";

            btnSearch.Text = "Search";
            btnSearch.Location = new Point(430, 149);
            btnSearch.Size = new Size(100, 32);
            btnSearch.Click += (s, e) => LoadCourses();

            btnClear.Text = "Clear";
            btnClear.Location = new Point(540, 149);
            btnClear.Size = new Size(100, 32);
            btnClear.Click += (s, e) =>
            {
                txtSearch.Clear();
                LoadCourses();
            };

            lblStatus.AutoSize = true;
            lblStatus.ForeColor = SystemColors.ControlDarkDark;
            lblStatus.Location = new Point(660, 157);

            AcceptButton = btnSearch;

            // grids
            StyleGrid(dgvCourses);
            dgvCourses.Location = new Point(30, 195);
            dgvCourses.Size = new Size(854, 180);
            dgvCourses.SelectionChanged += (s, e) =>
            {
                if (!_binding) LoadStudents();
            };

            lblStudents.Text = "Students in selected course";
            lblStudents.Font = new Font("Segoe UI Semibold", 11.25F, FontStyle.Bold);
            lblStudents.ForeColor = SystemColors.HotTrack;
            lblStudents.AutoSize = true;
            lblStudents.Location = new Point(30, 385);

            StyleGrid(dgvCourseStudents);
            dgvCourseStudents.Location = new Point(30, 415);
            dgvCourseStudents.Size = new Size(854, 230);

            Controls.Add(panelHeader);
            Controls.Add(lblTitle);
            Controls.Add(lblSearch);
            Controls.Add(txtSearch);
            Controls.Add(btnSearch);
            Controls.Add(btnClear);
            Controls.Add(lblStatus);
            Controls.Add(dgvCourses);
            Controls.Add(lblStudents);
            Controls.Add(dgvCourseStudents);

            Load += (s, e) => LoadCourses();
        }

        private static void StyleGrid(DataGridView grid)
        {
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.MultiSelect = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.BackgroundColor = Color.White;
            grid.EnableHeadersVisualStyles = false;
            grid.ColumnHeadersDefaultCellStyle.BackColor = SystemColors.Highlight;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 11.25F, FontStyle.Bold);
            grid.DefaultCellStyle.Font = new Font("Segoe UI", 11F);
            grid.RowTemplate.Height = 32;
        }

        // Makes % _ [ literal characters inside a LIKE pattern.
        private static string EscapeLike(string text)
        {
            return text.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]");
        }

        private void LoadCourses()
        {
            try
            {
                string pattern = "%" + EscapeLike(txtSearch.Text.Trim()) + "%";

                DataTable table = DbHelper.GetTable(
                    @"SELECT c.CourseID,
                             c.CourseCode,
                             c.CourseName,
                             (SELECT COUNT(*) FROM Enrollments e WHERE e.CourseID = c.CourseID) AS StudentsCount
                      FROM DoctorCourses dc
                      JOIN Courses c ON c.CourseID = dc.CourseID
                      WHERE dc.DoctorID = @DoctorID
                        AND (c.CourseCode LIKE @Search OR c.CourseName LIKE @Search)
                      ORDER BY c.CourseCode",
                    new SqlParameter("@DoctorID", SqlDbType.Int) { Value = Session.RelatedId ?? 0 },
                    new SqlParameter("@Search", SqlDbType.NVarChar, 150) { Value = pattern });

                _binding = true;
                dgvCourses.DataSource = table;
                _binding = false;

                if (dgvCourses.Columns["CourseID"] != null) dgvCourses.Columns["CourseID"]!.Visible = false;
                if (dgvCourses.Columns["CourseCode"] != null) dgvCourses.Columns["CourseCode"]!.HeaderText = "Code";
                if (dgvCourses.Columns["CourseName"] != null) dgvCourses.Columns["CourseName"]!.HeaderText = "Course";
                if (dgvCourses.Columns["StudentsCount"] != null) dgvCourses.Columns["StudentsCount"]!.HeaderText = "Students";

                lblStatus.Text = $"{table.Rows.Count} course(s) found.";
                LoadStudents();
            }
            catch (SqlException ex)
            {
                _binding = false;
                MessageBox.Show(DbHelper.FriendlyError(ex), "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadStudents()
        {
            if (dgvCourses.CurrentRow?.DataBoundItem is not DataRowView drv)
            {
                dgvCourseStudents.DataSource = null;
                lblStudents.Text = "Students in selected course";
                return;
            }

            int courseId = Convert.ToInt32(drv["CourseID"]);
            lblStudents.Text = "Students in " + Convert.ToString(drv["CourseCode"]);

            try
            {
                DataTable students = DbHelper.GetTable(
                    @"SELECT s.StudentID,
                             s.FullName AS [Name],
                             s.Department,
                             (SELECT COUNT(*) FROM AttendanceRecords a
                              WHERE a.EnrollmentID = e.EnrollmentID) AS Lectures,
                             (SELECT COUNT(*) FROM AttendanceRecords a
                              WHERE a.EnrollmentID = e.EnrollmentID
                                AND a.Status IN (N'Present', N'Late')) AS Attended,
                             (SELECT COUNT(*) FROM AttendanceRecords a
                              WHERE a.EnrollmentID = e.EnrollmentID
                                AND a.Status = N'Absent') AS Absent
                      FROM Enrollments e
                      JOIN Students s ON s.StudentID = e.StudentID
                      WHERE e.CourseID = @CourseID
                      ORDER BY s.StudentID",
                    new SqlParameter("@CourseID", SqlDbType.Int) { Value = courseId });

                dgvCourseStudents.DataSource = students;
            }
            catch (SqlException ex)
            {
                MessageBox.Show(DbHelper.FriendlyError(ex), "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
