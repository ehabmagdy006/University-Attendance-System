using System.Data;
using Microsoft.Data.SqlClient;

namespace University_Attendance_System
{
    public partial class MarkAttendance : Form
    {
        private DataTable roster = new DataTable();
        private bool _loading;
        private readonly AttendanceSummaryPanel summary = new();

        public MarkAttendance()
        {
            InitializeComponent();
            Gfx.ApplyHeader(panel1, label4, label3);
            panel1.Height = 73;

            // The old "Log out" button (button1) is now a Back button.
            button1.Text = "Back";
            button1.Click += (s, e) => Close();

            button2.Click += btnSave_Click;
            dtpDate.ValueChanged += (s, e) => LoadRoster();

            label13.Text = "Course";

            summary.Location = new Point(38, 532);
            summary.Size = new Size(840, 70);
            Controls.Add(summary);
        }

        private void MarkAttendance_Load(object sender, EventArgs e)
        {
            dtpDate.MaxDate = DateTime.Today;
            dtpDate.Value = DateTime.Today;

            SetupGrid();
            LoadCourses();
        }

        private void SetupGrid()
        {
            dgvAttendance.AutoGenerateColumns = false;
            dgvAttendance.AllowUserToAddRows = false;
            dgvAttendance.AllowUserToDeleteRows = false;
            dgvAttendance.RowHeadersVisible = false;
            dgvAttendance.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvAttendance.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvAttendance.BackgroundColor = Color.White;
            dgvAttendance.EnableHeadersVisualStyles = false;
            dgvAttendance.ColumnHeadersDefaultCellStyle.BackColor = SystemColors.Highlight;
            dgvAttendance.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            dgvAttendance.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 11.25F, FontStyle.Bold);
            dgvAttendance.DefaultCellStyle.Font = new Font("Segoe UI", 12F);
            dgvAttendance.RowTemplate.Height = 34;
            dgvAttendance.Height = 240;

            dgvAttendance.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "ID",
                DataPropertyName = "ID",
                HeaderText = "Student's ID",
                ReadOnly = true
            });
            dgvAttendance.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Name",
                DataPropertyName = "Name",
                HeaderText = "Student",
                ReadOnly = true
            });
            dgvAttendance.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "Department",
                DataPropertyName = "Department",
                HeaderText = "Department",
                ReadOnly = true
            });

            var status = new DataGridViewComboBoxColumn
            {
                Name = "Status",
                DataPropertyName = "Status",
                HeaderText = "Attendance Status",
                FlatStyle = FlatStyle.Flat
            };
            status.DefaultCellStyle.NullValue = "";
            status.Items.AddRange("Present", "Absent", "Late");
            dgvAttendance.Columns.Add(status);

            dgvAttendance.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (dgvAttendance.IsCurrentCellDirty)
                    dgvAttendance.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            dgvAttendance.CellFormatting += dgvAttendance_CellFormatting;
            dgvAttendance.DataError += (s, e) => { e.ThrowException = false; };
        }

        private void dgvAttendance_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || dgvAttendance.Columns[e.ColumnIndex].Name != "Status") return;

            string value = Convert.ToString(e.Value) ?? "";
            e.CellStyle.ForeColor = value == "Absent" ? Color.Firebrick
                                  : value == "Late" ? Color.DarkOrange
                                  : Color.SeaGreen;
        }

        // The course list comes from the database: only the courses this doctor teaches.
        private void LoadCourses()
        {
            _loading = true;
            try
            {
                DataTable courses = DbHelper.GetTable(
                    @"SELECT c.CourseID,
                             c.CourseCode + N' - ' + c.CourseName AS CourseDisplay
                      FROM DoctorCourses dc
                      JOIN Courses c ON c.CourseID = dc.CourseID
                      WHERE dc.DoctorID = @DoctorID
                      ORDER BY c.CourseCode",
                    new SqlParameter("@DoctorID", SqlDbType.Int) { Value = Session.RelatedId ?? 0 });

                comboBox4.DataSource = null;
                comboBox4.Items.Clear();
                comboBox4.DisplayMember = "CourseDisplay";
                comboBox4.ValueMember = "CourseID";
                comboBox4.DataSource = courses;
                comboBox4.SelectedIndex = courses.Rows.Count > 0 ? 0 : -1;

                if (courses.Rows.Count == 0)
                    MessageBox.Show("No courses are assigned to this doctor.", "No Courses",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (SqlException ex)
            {
                MessageBox.Show(DbHelper.FriendlyError(ex), "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _loading = false;
            }

            LoadRoster();
        }

        private int? CurrentCourseId()
        {
            if (comboBox4.SelectedItem is DataRowView drv)
                return Convert.ToInt32(drv["CourseID"]);
            return null;
        }

        // Loads the students enrolled in the selected course.
        // If attendance was already saved for the chosen date, the saved status is shown.
        private void LoadRoster()
        {
            if (_loading) return;

            if (CurrentCourseId() is not int courseId)
            {
                dgvAttendance.DataSource = null;
                return;
            }

            try
            {
                roster = DbHelper.GetTable(
                    @"SELECT e.EnrollmentID,
                             s.StudentID AS ID,
                             s.FullName AS Name,
                             s.Department AS Department,
                             a.Status AS Status
                      FROM Enrollments e
                      JOIN Students s ON s.StudentID = e.StudentID
                      LEFT JOIN AttendanceRecords a
                             ON a.EnrollmentID = e.EnrollmentID
                            AND a.AttendanceDate = @Date
                      WHERE e.CourseID = @CourseID
                      ORDER BY s.StudentID",
                    new SqlParameter("@Date", SqlDbType.Date) { Value = dtpDate.Value.Date },
                    new SqlParameter("@CourseID", SqlDbType.Int) { Value = courseId });

                dgvAttendance.DataSource = roster;
                RefreshSummary(courseId);
            }
            catch (SqlException ex)
            {
                MessageBox.Show(DbHelper.FriendlyError(ex), "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefreshSummary(int courseId)
        {
            var (total, attended, absent) = DbHelper.GetAttendanceSummary(null, courseId);
            summary.SetData(total, attended, absent, "Total records");
        }

        private void comboBox4_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (_loading) return;
            LoadRoster();
        }

        // Saves one attendance row per student inside ONE transaction (all or nothing).
        private void btnSave_Click(object? sender, EventArgs e)
        {
            if (CurrentCourseId() is not int courseId)
            {
                MessageBox.Show("Please select a course", "Missing Data", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            dgvAttendance.EndEdit();

            foreach (DataRow row in roster.Rows)
            {
                if (row["Status"] == DBNull.Value ||
                    string.IsNullOrWhiteSpace(Convert.ToString(row["Status"])))
                {
                    MessageBox.Show(
                        "Please choose Present, Absent, or Late for every student before saving.",
                        "Attendance Incomplete",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }
            }

            if (roster.Rows.Count == 0)
            {
                MessageBox.Show("No students are enrolled in this course.", "Nothing to save",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            DateTime date = dtpDate.Value.Date;
            int present = 0, absent = 0, late = 0;

            try
            {
                using SqlConnection con = DbHelper.GetConnection();
                con.Open();
                using SqlTransaction tx = con.BeginTransaction();

                try
                {
                    const string saveSql = @"
UPDATE AttendanceRecords
SET Status = @Status
WHERE EnrollmentID = @EnrollmentID AND AttendanceDate = @Date;

IF @@ROWCOUNT = 0
    INSERT INTO AttendanceRecords (EnrollmentID, AttendanceDate, Status)
    VALUES (@EnrollmentID, @Date, @Status);";

                    foreach (DataRow row in roster.Rows)
                    {
                        string status = Convert.ToString(row["Status"]) ?? "";

                        using SqlCommand cmd = new SqlCommand(saveSql, con, tx);
                        cmd.Parameters.Add("@EnrollmentID", SqlDbType.Int).Value = Convert.ToInt32(row["EnrollmentID"]);
                        cmd.Parameters.Add("@Date", SqlDbType.Date).Value = date;
                        cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 20).Value = status;
                        cmd.ExecuteNonQuery();

                        if (status == "Absent") absent++;
                        else if (status == "Late") late++;
                        else present++;
                    }

                    using SqlCommand log = new SqlCommand(
                        "INSERT INTO AuditLog (ActionText) VALUES (@Text)", con, tx);
                    log.Parameters.Add("@Text", SqlDbType.NVarChar, 200).Value =
                        $"Doctor {Session.RelatedId} saved attendance for course {courseId} on {date:yyyy-MM-dd}";
                    log.ExecuteNonQuery();

                    tx.Commit();
                }
                catch
                {
                    try { tx.Rollback(); } catch { }
                    throw;
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show(DbHelper.FriendlyError(ex), "Save Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            MessageBox.Show(
                $"Attendance saved for {comboBox4.Text} on {date:yyyy-MM-dd}.\nPresent: {present}\nAbsent: {absent}\nLate: {late}",
                "Saved", MessageBoxButtons.OK, MessageBoxIcon.Information);

            LoadRoster();   // refresh from the database
        }
    }
}
