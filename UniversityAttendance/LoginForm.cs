using System.Data;
using Microsoft.Data.SqlClient;

namespace University_Attendance_System
{
    public partial class LoginForm : Form
    {
        public LoginForm()
        {
            InitializeComponent();
        }

        private void chkShowPassword_CheckedChanged(object sender, EventArgs e)
        {
            txtPassword.UseSystemPasswordChar = !chkShowPassword.Checked;
        }

        private void LoginForm_Load(object sender, EventArgs e)
        {
            txtUsername.Focus();
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtUsername.Text) || string.IsNullOrWhiteSpace(txtPassword.Text))
            {
                MessageBox.Show("Enter username and password.", "Missing Data", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // The password is compared as a SHA-256 hash inside SQL Server.
                DataTable result = DbHelper.GetTable(
                    @"SELECT Role, RelatedID
                      FROM Users
                      WHERE Username = @Username
                        AND PasswordHash = HASHBYTES('SHA2_256', @Password)",
                    new SqlParameter("@Username", SqlDbType.NVarChar, 100) { Value = txtUsername.Text.Trim() },
                    new SqlParameter("@Password", SqlDbType.NVarChar, 100) { Value = txtPassword.Text });

                if (result.Rows.Count == 0)
                {
                    MessageBox.Show("Invalid username or password.", "Login Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                string role = Convert.ToString(result.Rows[0]["Role"]) ?? "";
                int? relatedId = result.Rows[0]["RelatedID"] is DBNull
                    ? null
                    : Convert.ToInt32(result.Rows[0]["RelatedID"]);

                if ((role == "Doctor" || role == "Student") && relatedId == null)
                {
                    MessageBox.Show("This account is not linked to a doctor/student record.", "Login Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                Form? next = null;
                if (role == "Admin") next = new AdminDashboard();
                else if (role == "Doctor") next = new DoctorDashboard();
                else if (role == "Student") next = new StudentDashboardForm();

                if (next == null)
                {
                    MessageBox.Show("Unknown account role.", "Login Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                Session.Role = role;
                Session.RelatedId = relatedId;

                Nav.Open(next);
                this.Close();
            }
            catch (SqlException ex)
            {
                MessageBox.Show(DbHelper.FriendlyError(ex), "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void label1_Click(object sender, EventArgs e)
        {
        }
    }
}
