using Microsoft.Data.SqlClient;
using System.Data;

namespace University_Attendance_System
{
    public partial class ManageStudentsForm : Form
    {
        private readonly BindingSource studentsBindingSource = new BindingSource();

        public ManageStudentsForm()
        {
            InitializeComponent();
            Gfx.ApplyHeader(panel1, label6, label7);
            dgvStudents.CellClick += dgvStudents_CellClick;
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void ManageStudentsForm_Load(object sender, EventArgs e)
        {
            LoadSubjects();
            LoadStudents();
        }

        // Subject list = courses table
        private void LoadSubjects()
        {
            try
            {
                DataTable courses = DbHelper.GetTable(
                    @"SELECT CourseID, CourseCode + N' - ' + CourseName AS CourseDisplay
                      FROM Courses
                      ORDER BY CourseCode");

                cmbSubject.DataSource = null;
                cmbSubject.Items.Clear();
                cmbSubject.DisplayMember = "CourseDisplay";
                cmbSubject.ValueMember = "CourseID";
                cmbSubject.DataSource = courses;
                cmbSubject.SelectedIndex = -1;
            }
            catch (SqlException ex)
            {
                MessageBox.Show(DbHelper.FriendlyError(ex));
            }
        }

        // READ: fill a DataTable with SqlDataAdapter and bind it through a BindingSource
        private void LoadStudents()
        {
            try
            {
                DataTable dt = DbHelper.GetTable(
                    @"SELECT s.StudentID,
                             s.FullName,
                             s.Email,
                             s.Department,
                             s.AcademicLevel,
                             (SELECT STRING_AGG(c.CourseCode, N', ')
                              FROM Enrollments e
                              JOIN Courses c ON c.CourseID = e.CourseID
                              WHERE e.StudentID = s.StudentID) AS Subjects
                      FROM Students s
                      ORDER BY s.StudentID");

                dgvStudents.AutoGenerateColumns = false;

                colID.DataPropertyName = "StudentID";
                colName.DataPropertyName = "FullName";
                colEmail.DataPropertyName = "Email";
                colDepartment.DataPropertyName = "Department";
                colYear.DataPropertyName = "AcademicLevel";
                colSubject.DataPropertyName = "Subjects";

                studentsBindingSource.DataSource = dt;
                dgvStudents.DataSource = studentsBindingSource;
            }
            catch (SqlException ex)
            {
                MessageBox.Show(DbHelper.FriendlyError(ex));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading students: " + ex.Message);
            }
        }

        private int? SelectedSubjectId()
        {
            if (cmbSubject.SelectedItem is DataRowView drv)
                return Convert.ToInt32(drv["CourseID"]);
            return null;
        }

        // Validates the input controls. Returns false (after showing a message) if something is wrong.
        private bool ReadInput(out int studentId, out int level, out string name, out string? email)
        {
            studentId = 0;
            level = 0;
            name = txtStudentName.Text.Trim();
            email = string.IsNullOrWhiteSpace(txtEmail.Text) ? null : txtEmail.Text.Trim();

            if (string.IsNullOrWhiteSpace(txtStudentID.Text) ||
                string.IsNullOrWhiteSpace(name) ||
                string.IsNullOrWhiteSpace(cmbDepartment.Text) ||
                string.IsNullOrWhiteSpace(cmbYear.Text))
            {
                MessageBox.Show("Please fill in all required fields.");
                return false;
            }

            if (!int.TryParse(txtStudentID.Text, out studentId) || studentId <= 0 ||
                !int.TryParse(cmbYear.Text, out level))
            {
                MessageBox.Show("Student ID and Academic Year must be numbers.");
                return false;
            }

            if (email != null && (!email.Contains('@') || !email.Contains('.')))
            {
                MessageBox.Show("Please enter a valid Email.");
                return false;
            }

            return true;
        }

        // CREATE: student + login account + enrollment, all in ONE transaction
        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (!ReadInput(out int studentId, out int level, out string name, out string? email))
                return;

            int? courseId = SelectedSubjectId();

            try
            {
                using SqlConnection con = DbHelper.GetConnection();
                con.Open();
                using SqlTransaction tx = con.BeginTransaction();

                try
                {
                    using (SqlCommand cmd = new SqlCommand(
                        @"INSERT INTO Students (StudentID, FullName, Department, AcademicLevel, Email)
                          VALUES (@StudentID, @FullName, @Department, @AcademicLevel, @Email)", con, tx))
                    {
                        cmd.Parameters.Add("@StudentID", SqlDbType.Int).Value = studentId;
                        cmd.Parameters.Add("@FullName", SqlDbType.NVarChar, 100).Value = name;
                        cmd.Parameters.Add("@Department", SqlDbType.NVarChar, 50).Value = cmbDepartment.Text;
                        cmd.Parameters.Add("@AcademicLevel", SqlDbType.Int).Value = level;
                        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = (object?)email ?? DBNull.Value;
                        cmd.ExecuteNonQuery();
                    }

                    if (email != null)
                    {
                        // login account, default password: 123
                        using SqlCommand cmd = new SqlCommand(
                            @"INSERT INTO Users (Username, PasswordHash, Role, RelatedID)
                              VALUES (@Email, HASHBYTES('SHA2_256', N'123'), N'Student', @StudentID)", con, tx);
                        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = email;
                        cmd.Parameters.Add("@StudentID", SqlDbType.Int).Value = studentId;
                        cmd.ExecuteNonQuery();
                    }

                    if (courseId != null)
                    {
                        using SqlCommand cmd = new SqlCommand(
                            "INSERT INTO Enrollments (StudentID, CourseID) VALUES (@StudentID, @CourseID)", con, tx);
                        cmd.Parameters.Add("@StudentID", SqlDbType.Int).Value = studentId;
                        cmd.Parameters.Add("@CourseID", SqlDbType.Int).Value = courseId.Value;
                        cmd.ExecuteNonQuery();
                    }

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
                MessageBox.Show(DbHelper.FriendlyError(ex));
                return;
            }

            MessageBox.Show("Student added successfully.");
            LoadStudents();
        }

        // UPDATE
        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (dgvStudents.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a student first");
                return;
            }

            if (!ReadInput(out int studentId, out int level, out string name, out string? email))
                return;

            int? courseId = SelectedSubjectId();

            try
            {
                using SqlConnection con = DbHelper.GetConnection();
                con.Open();
                using SqlTransaction tx = con.BeginTransaction();

                try
                {
                    int affected;
                    using (SqlCommand cmd = new SqlCommand(
                        @"UPDATE Students
                          SET FullName = @FullName,
                              Department = @Department,
                              AcademicLevel = @AcademicLevel,
                              Email = @Email
                          WHERE StudentID = @StudentID", con, tx))
                    {
                        cmd.Parameters.Add("@StudentID", SqlDbType.Int).Value = studentId;
                        cmd.Parameters.Add("@FullName", SqlDbType.NVarChar, 100).Value = name;
                        cmd.Parameters.Add("@Department", SqlDbType.NVarChar, 50).Value = cmbDepartment.Text;
                        cmd.Parameters.Add("@AcademicLevel", SqlDbType.Int).Value = level;
                        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = (object?)email ?? DBNull.Value;
                        affected = cmd.ExecuteNonQuery();
                    }

                    if (affected == 0)
                    {
                        tx.Rollback();
                        MessageBox.Show("Student not found. (The Student ID cannot be changed.)");
                        return;
                    }

                    if (email != null)
                    {
                        using SqlCommand cmd = new SqlCommand(
                            @"IF EXISTS (SELECT 1 FROM Users WHERE Role = N'Student' AND RelatedID = @StudentID)
                                  UPDATE Users SET Username = @Email
                                  WHERE Role = N'Student' AND RelatedID = @StudentID
                              ELSE
                                  INSERT INTO Users (Username, PasswordHash, Role, RelatedID)
                                  VALUES (@Email, HASHBYTES('SHA2_256', N'123'), N'Student', @StudentID)", con, tx);
                        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = email;
                        cmd.Parameters.Add("@StudentID", SqlDbType.Int).Value = studentId;
                        cmd.ExecuteNonQuery();
                    }

                    if (courseId != null)
                    {
                        using SqlCommand cmd = new SqlCommand(
                            @"IF NOT EXISTS (SELECT 1 FROM Enrollments WHERE StudentID = @StudentID AND CourseID = @CourseID)
                                  INSERT INTO Enrollments (StudentID, CourseID) VALUES (@StudentID, @CourseID)", con, tx);
                        cmd.Parameters.Add("@StudentID", SqlDbType.Int).Value = studentId;
                        cmd.Parameters.Add("@CourseID", SqlDbType.Int).Value = courseId.Value;
                        cmd.ExecuteNonQuery();
                    }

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
                MessageBox.Show(DbHelper.FriendlyError(ex));
                return;
            }

            MessageBox.Show("Student Updated Successfully");
            LoadStudents();
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            txtStudentID.Clear();
            txtStudentName.Clear();
            txtEmail.Clear();
            txtSearch.Clear();
            cmbDepartment.SelectedIndex = -1;
            cmbYear.SelectedIndex = -1;
            cmbSubject.SelectedIndex = -1;
        }

        private void FillFromRow(int rowIndex)
        {
            if (rowIndex < 0) return;
            if (dgvStudents.Rows[rowIndex].DataBoundItem is not DataRowView drv) return;

            txtStudentID.Text = Convert.ToString(drv["StudentID"]);
            txtStudentName.Text = Convert.ToString(drv["FullName"]);
            txtEmail.Text = drv["Email"] is DBNull ? "" : Convert.ToString(drv["Email"]);
            cmbDepartment.Text = Convert.ToString(drv["Department"]);
            cmbYear.Text = Convert.ToString(drv["AcademicLevel"]);
            cmbSubject.SelectedIndex = -1;
        }

        private void dgvStudents_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            FillFromRow(e.RowIndex);
        }

        private void dgvStudents_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
            FillFromRow(e.RowIndex);
        }

        // DELETE: login account + student (enrollments/attendance are deleted by ON DELETE CASCADE)
        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvStudents.SelectedRows.Count == 0 ||
                dgvStudents.SelectedRows[0].DataBoundItem is not DataRowView selected)
            {
                MessageBox.Show("Please select a student first");
                return;
            }

            int studentId = Convert.ToInt32(selected["StudentID"]);

            DialogResult result = MessageBox.Show(
                "Are you sure you want to delete this student?\nHis enrollments and attendance records will be deleted too.",
                "Confirm Delete",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result != DialogResult.Yes) return;

            try
            {
                using SqlConnection con = DbHelper.GetConnection();
                con.Open();
                using SqlTransaction tx = con.BeginTransaction();

                try
                {
                    using (SqlCommand cmd = new SqlCommand(
                        "DELETE FROM Users WHERE Role = N'Student' AND RelatedID = @StudentID", con, tx))
                    {
                        cmd.Parameters.Add("@StudentID", SqlDbType.Int).Value = studentId;
                        cmd.ExecuteNonQuery();
                    }

                    int affected;
                    using (SqlCommand cmd = new SqlCommand(
                        "DELETE FROM Students WHERE StudentID = @StudentID", con, tx))
                    {
                        cmd.Parameters.Add("@StudentID", SqlDbType.Int).Value = studentId;
                        affected = cmd.ExecuteNonQuery();
                    }

                    if (affected == 0)
                    {
                        tx.Rollback();
                        MessageBox.Show("Student not found.");
                        return;
                    }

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
                MessageBox.Show(DbHelper.FriendlyError(ex));
                return;
            }

            MessageBox.Show("Student Deleted Successfully");
            btnClear_Click(this, EventArgs.Empty);
            LoadStudents();
        }

        // SEARCH by ID (parameterized query)
        private void btnSearch_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(txtSearch.Text, out int id))
            {
                MessageBox.Show("Please enter a valid Student ID");
                return;
            }

            try
            {
                DataTable found = DbHelper.GetTable(
                    "SELECT StudentID FROM Students WHERE StudentID = @StudentID",
                    new SqlParameter("@StudentID", SqlDbType.Int) { Value = id });

                if (found.Rows.Count == 0)
                {
                    MessageBox.Show("Student Not Found");
                    return;
                }

                foreach (DataGridViewRow row in dgvStudents.Rows)
                {
                    if (row.DataBoundItem is DataRowView drv && Convert.ToInt32(drv["StudentID"]) == id)
                    {
                        dgvStudents.ClearSelection();
                        row.Selected = true;
                        dgvStudents.CurrentCell = row.Cells[0];
                        FillFromRow(row.Index);
                        break;
                    }
                }
            }
            catch (SqlException ex)
            {
                MessageBox.Show(DbHelper.FriendlyError(ex));
            }
        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
        }

        private void cmbDepartment_SelectedIndexChanged(object sender, EventArgs e)
        {
        }
    }
}
