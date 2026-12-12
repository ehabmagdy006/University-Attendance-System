using System;
using System.Data;
using Microsoft.Data.SqlClient;

namespace University_Attendance_System
{
    public static class DbHelper
    {
        // Set once at startup by DbSetup (environment variable -> appsettings.json -> auto-detect).
        private static string? _connectionString;

        public static string ConnectionString =>
            _connectionString ??= @"Server=.\SQLEXPRESS;Database=UniversityAttendanceDB;Integrated Security=True;TrustServerCertificate=True;";

        public static void Configure(string connectionString) => _connectionString = connectionString;

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(ConnectionString);
        }

        public static bool TestConnection(out string message)
        {
            try
            {
                using SqlConnection con = GetConnection();
                con.Open();
                message = "Connection successful.";
                return true;
            }
            catch (SqlException ex)
            {
                message = "Database error:\n" + ex.Message;
                return false;
            }
            catch (Exception ex)
            {
                message = "Error:\n" + ex.Message;
                return false;
            }
        }

        public static int GetTotalStudents()
        {
            const string sql = "SELECT COUNT(*) FROM Students;";

            using SqlConnection con = GetConnection();
            using SqlCommand cmd = new SqlCommand(sql, con);
            con.Open();

            object result = cmd.ExecuteScalar();
            return (result == null || result == DBNull.Value) ? 0 : Convert.ToInt32(result);
        }

        public static int GetTotalAttendanceRecords()
        {
            const string sql = "SELECT COUNT(*) FROM AttendanceRecords;";

            using SqlConnection con = GetConnection();
            using SqlCommand cmd = new SqlCommand(sql, con);
            con.Open();

            object result = cmd.ExecuteScalar();
            return (result == null || result == DBNull.Value) ? 0 : Convert.ToInt32(result);
        }

        // Runs a (parameterized) SELECT and returns the rows in a DataTable (SqlDataAdapter.Fill).
        public static DataTable GetTable(string sql, params SqlParameter[] parameters)
        {
            DataTable table = new DataTable();

            using SqlConnection con = GetConnection();
            using SqlCommand cmd = new SqlCommand(sql, con);
            if (parameters.Length > 0)
                cmd.Parameters.AddRange(parameters);

            using SqlDataAdapter adapter = new SqlDataAdapter(cmd);
            adapter.Fill(table);
            return table;
        }

        // Attendance numbers for reports/charts. Pass null to ignore a filter.
        // Attended = Present + Late.
        public static (int Total, int Attended, int Absent) GetAttendanceSummary(int? studentId, int? courseId)
        {
            const string sql = @"
SELECT COUNT(*) AS Total,
       ISNULL(SUM(CASE WHEN a.Status IN (N'Present', N'Late') THEN 1 ELSE 0 END), 0) AS Attended,
       ISNULL(SUM(CASE WHEN a.Status = N'Absent' THEN 1 ELSE 0 END), 0) AS Absent
FROM AttendanceRecords a
JOIN Enrollments e ON e.EnrollmentID = a.EnrollmentID
WHERE (@StudentID IS NULL OR e.StudentID = @StudentID)
  AND (@CourseID IS NULL OR e.CourseID = @CourseID);";

            using SqlConnection con = GetConnection();
            using SqlCommand cmd = new SqlCommand(sql, con);
            cmd.Parameters.Add("@StudentID", SqlDbType.Int).Value = (object?)studentId ?? DBNull.Value;
            cmd.Parameters.Add("@CourseID", SqlDbType.Int).Value = (object?)courseId ?? DBNull.Value;
            con.Open();

            using SqlDataReader reader = cmd.ExecuteReader();
            if (reader.Read())
                return (reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2));

            return (0, 0, 0);
        }

        // Turns common SQL error numbers into messages a user can understand.
        public static string FriendlyError(SqlException ex)
        {
            return ex.Number switch
            {
                2627 or 2601 => "This record already exists (duplicate ID or email).",
                547 => "This operation conflicts with related data (foreign key constraint).",
                207 or 208 => "A table or column is missing. Run Database/SetupDatabase.sql first.\n\n" + ex.Message,
                _ => "Database error:\n" + ex.Message
            };
        }
    }
}
