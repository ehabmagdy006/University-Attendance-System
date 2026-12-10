using Microsoft.Data.SqlClient;
using System.Data;

namespace University_Attendance_System
{
    public partial class ManageDoctorsForm : Form
    {
        private readonly BindingSource doctorsBindingSource = new BindingSource();

        public ManageDoctorsForm()
        {
            InitializeComponent();
            Gfx.ApplyHeader(panel1, label8, label9);
            Load += (s, e) => LoadDoctors();
        }

        private void btnBack_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        private void ManageDoctorsForm_Load(object sender, EventArgs e)
        {
        }

        // READ: DataTable + SqlDataAdapter + BindingSource -> DataGridView
        private void LoadDoctors()
        {
            try
            {
                DataTable dt = DbHelper.GetTable(
                    @"SELECT DoctorID, FullName, Email, Department, Specialization
                      FROM Doctors
                      ORDER BY DoctorID");

                dgvDoctors.AutoGenerateColumns = false;

                colDoctorID.DataPropertyName = "DoctorID";
                colDoctorName.DataPropertyName = "FullName";
                colEmail.DataPropertyName = "Email";
                colDepartment.DataPropertyName = "Department";
                colSpecialization.DataPropertyName = "Specialization";

                doctorsBindingSource.DataSource = dt;
                dgvDoctors.DataSource = doctorsBindingSource;
            }
            catch (SqlException ex)
            {
                MessageBox.Show(DbHelper.FriendlyError(ex));
            }
        }

        private bool ReadInput(out int id)
        {
            id = 0;

            if (!int.TryParse(txtDoctorID.Text, out id) || id <= 0)
            {
                MessageBox.Show("Please enter a valid Doctor ID");
                return false;
            }

            if (string.IsNullOrWhiteSpace(txtDoctorName.Text))
            {
                MessageBox.Show("Please enter Doctor Name");
                return false;
            }

            if (!txtDoctorEmail.Text.Contains('@') || !txtDoctorEmail.Text.Contains('.'))
            {
                MessageBox.Show("Please enter a valid Email");
                return false;
            }

            if (cmbDepartment.SelectedIndex == -1 || string.IsNullOrWhiteSpace(txtSpecialization.Text))
            {
                MessageBox.Show("Please select Department and enter Specialization");
                return false;
            }

            return true;
        }

        // CREATE: doctor + login account in ONE transaction
        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (!ReadInput(out int id)) return;

            try
            {
                using SqlConnection con = DbHelper.GetConnection();
                con.Open();
                using SqlTransaction tx = con.BeginTransaction();

                try
                {
                    using (SqlCommand cmd = new SqlCommand(
                        @"INSERT INTO Doctors (DoctorID, FullName, Email, Department, Specialization)
                          VALUES (@DoctorID, @FullName, @Email, @Department, @Specialization)", con, tx))
                    {
                        cmd.Parameters.Add("@DoctorID", SqlDbType.Int).Value = id;
                        cmd.Parameters.Add("@FullName", SqlDbType.NVarChar, 100).Value = txtDoctorName.Text.Trim();
                        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = txtDoctorEmail.Text.Trim();
                        cmd.Parameters.Add("@Department", SqlDbType.NVarChar, 50).Value = cmbDepartment.Text;
                        cmd.Parameters.Add("@Specialization", SqlDbType.NVarChar, 100).Value = txtSpecialization.Text.Trim();
                        cmd.ExecuteNonQuery();
                    }

                    // login account, default password: 123
                    using (SqlCommand cmd = new SqlCommand(
                        @"INSERT INTO Users (Username, PasswordHash, Role, RelatedID)
                          VALUES (@Email, HASHBYTES('SHA2_256', N'123'), N'Doctor', @DoctorID)", con, tx))
                    {
                        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = txtDoctorEmail.Text.Trim();
                        cmd.Parameters.Add("@DoctorID", SqlDbType.Int).Value = id;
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

            MessageBox.Show("Doctor added successfully.");
            LoadDoctors();
        }

        // UPDATE
        private void btnUpdate_Click(object sender, EventArgs e)
        {
            if (dgvDoctors.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select a doctor first");
                return;
            }

            if (!ReadInput(out int id)) return;

            try
            {
                using SqlConnection con = DbHelper.GetConnection();
                con.Open();
                using SqlTransaction tx = con.BeginTransaction();

                try
                {
                    int affected;
                    using (SqlCommand cmd = new SqlCommand(
                        @"UPDATE Doctors
                          SET FullName = @FullName,
                              Email = @Email,
                              Department = @Department,
                              Specialization = @Specialization
                          WHERE DoctorID = @DoctorID", con, tx))
                    {
                        cmd.Parameters.Add("@DoctorID", SqlDbType.Int).Value = id;
                        cmd.Parameters.Add("@FullName", SqlDbType.NVarChar, 100).Value = txtDoctorName.Text.Trim();
                        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = txtDoctorEmail.Text.Trim();
                        cmd.Parameters.Add("@Department", SqlDbType.NVarChar, 50).Value = cmbDepartment.Text;
                        cmd.Parameters.Add("@Specialization", SqlDbType.NVarChar, 100).Value = txtSpecialization.Text.Trim();
                        affected = cmd.ExecuteNonQuery();
                    }

                    if (affected == 0)
                    {
                        tx.Rollback();
                        MessageBox.Show("Doctor not found. (The Doctor ID cannot be changed.)");
                        return;
                    }

                    using (SqlCommand cmd = new SqlCommand(
                        @"UPDATE Users SET Username = @Email
                          WHERE Role = N'Doctor' AND RelatedID = @DoctorID", con, tx))
                    {
                        cmd.Parameters.Add("@Email", SqlDbType.NVarChar, 100).Value = txtDoctorEmail.Text.Trim();
                        cmd.Parameters.Add("@DoctorID", SqlDbType.Int).Value = id;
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

            MessageBox.Show("Doctor Updated Successfully");
            LoadDoctors();
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            txtDoctorID.Clear();
            txtDoctorName.Clear();
            txtDoctorEmail.Clear();
            txtSearch.Clear();
            cmbDepartment.SelectedIndex = -1;
            txtSpecialization.Clear();
        }

        // DELETE: login account + doctor (his course assignments are deleted by ON DELETE CASCADE)
        private void btnDelete_Click(object sender, EventArgs e)
        {
            if (dgvDoctors.SelectedRows.Count == 0 ||
                dgvDoctors.SelectedRows[0].DataBoundItem is not DataRowView selected)
            {
                MessageBox.Show("Please select a doctor first");
                return;
            }

            int id = Convert.ToInt32(selected["DoctorID"]);

            DialogResult result = MessageBox.Show(
                "Are you sure you want to delete this doctor?",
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
                        "DELETE FROM Users WHERE Role = N'Doctor' AND RelatedID = @DoctorID", con, tx))
                    {
                        cmd.Parameters.Add("@DoctorID", SqlDbType.Int).Value = id;
                        cmd.ExecuteNonQuery();
                    }

                    int affected;
                    using (SqlCommand cmd = new SqlCommand(
                        "DELETE FROM Doctors WHERE DoctorID = @DoctorID", con, tx))
                    {
                        cmd.Parameters.Add("@DoctorID", SqlDbType.Int).Value = id;
                        affected = cmd.ExecuteNonQuery();
                    }

                    if (affected == 0)
                    {
                        tx.Rollback();
                        MessageBox.Show("Doctor not found.");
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

            MessageBox.Show("Doctor Deleted Successfully");
            btnClear_Click(this, EventArgs.Empty);
            LoadDoctors();
        }

        // SEARCH by ID (parameterized query)
        private void btnSearch_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(txtSearch.Text, out int id))
            {
                MessageBox.Show("Please enter a valid Doctor ID");
                return;
            }

            try
            {
                DataTable found = DbHelper.GetTable(
                    "SELECT DoctorID FROM Doctors WHERE DoctorID = @DoctorID",
                    new SqlParameter("@DoctorID", SqlDbType.Int) { Value = id });

                if (found.Rows.Count == 0)
                {
                    MessageBox.Show("Doctor Not Found");
                    return;
                }

                foreach (DataGridViewRow row in dgvDoctors.Rows)
                {
                    if (row.DataBoundItem is DataRowView drv && Convert.ToInt32(drv["DoctorID"]) == id)
                    {
                        dgvDoctors.ClearSelection();
                        row.Selected = true;
                        dgvDoctors.CurrentCell = row.Cells[0];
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

        private void FillFromRow(int rowIndex)
        {
            if (rowIndex < 0) return;
            if (dgvDoctors.Rows[rowIndex].DataBoundItem is not DataRowView drv) return;

            txtDoctorID.Text = Convert.ToString(drv["DoctorID"]);
            txtDoctorName.Text = Convert.ToString(drv["FullName"]);
            txtDoctorEmail.Text = Convert.ToString(drv["Email"]);
            cmbDepartment.Text = Convert.ToString(drv["Department"]);
            txtSpecialization.Text = Convert.ToString(drv["Specialization"]);
        }

        private void dgvDoctors_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            FillFromRow(e.RowIndex);
        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
        }

        private void dgvDoctors_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {
        }
    }
}
