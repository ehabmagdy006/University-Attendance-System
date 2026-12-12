using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace University_Attendance_System
{
    // Makes the application run on any machine:
    //  1) finds a SQL Server (setting -> auto-detect), 2) creates the database and tables if missing.
    internal static class DbSetup
    {
        public const string DatabaseName = "UniversityAttendanceDB";
        public const string EnvVariable = "UNIVERSITY_ATTENDANCE_CONNECTION";

        // tried (in parallel) when nothing is configured
        private static readonly string[] CandidateServers =
        {
            @".\SQLEXPRESS",
            @"(localdb)\MSSQLLocalDB",
            "localhost",
            @".\MSSQLSERVER01"
        };

        public static bool Initialize(out string error)
        {
            error = "";
            try
            {
                SqlConnectionStringBuilder? builder = FindServer(out error);
                if (builder == null) return false;

                RunSetupScript(builder);

                builder.InitialCatalog = DatabaseName;
                builder.ConnectTimeout = 15;
                DbHelper.Configure(builder.ConnectionString);
                return true;
            }
            catch (SqlException ex)
            {
                error = "Database setup failed:\n" + ex.Message;
                return false;
            }
            catch (Exception ex)
            {
                error = "Startup error:\n" + ex.Message;
                return false;
            }
        }

        // ---------- 1) find a server ----------
        private static SqlConnectionStringBuilder? FindServer(out string error)
        {
            error = "";

            // a) environment variable (full connection string)
            string? env = Environment.GetEnvironmentVariable(EnvVariable);
            if (!string.IsNullOrWhiteSpace(env))
                return ProbeOne(MasterFrom(new SqlConnectionStringBuilder(env)), "environment variable " + EnvVariable, out error);

            // b) appsettings.json next to the .exe
            (string server, string conn) = ReadAppSettings();
            if (conn.Length > 0)
                return ProbeOne(MasterFrom(new SqlConnectionStringBuilder(conn)), "appsettings.json (ConnectionString)", out error);
            if (server.Length > 0)
                return ProbeOne(ForServer(server), "appsettings.json (Server = " + server + ")", out error);

            // c) auto-detect
            var builders = CandidateServers.Select(ForServer).ToArray();
            var tasks = builders.Select(b => Task.Run(() => Probe(b))).ToArray();
            Task.WaitAll(tasks);

            for (int i = 0; i < builders.Length; i++)
                if (tasks[i].Result == null) return builders[i];

            error = "No SQL Server was found on this computer.\n\nTried:\n  " +
                    string.Join("\n  ", CandidateServers) +
                    "\n\nInstall SQL Server Express (or LocalDB), or put your server name in appsettings.json:\n" +
                    "  { \"Server\": \"MYPC\\\\SQLEXPRESS\" }";
            return null;
        }

        private static SqlConnectionStringBuilder? ProbeOne(SqlConnectionStringBuilder b, string source, out string error)
        {
            string? err = Probe(b);
            error = err == null ? "" : $"Cannot connect to SQL Server ({source}).\n\n{err}";
            return err == null ? b : null;
        }

        private static string? Probe(SqlConnectionStringBuilder b)
        {
            try
            {
                using SqlConnection con = new SqlConnection(b.ConnectionString);
                con.Open();
                return null;
            }
            catch (Exception ex)
            {
                return ex.Message;
            }
        }

        private static SqlConnectionStringBuilder ForServer(string server) => new SqlConnectionStringBuilder
        {
            DataSource = server,
            InitialCatalog = "master",
            IntegratedSecurity = true,
            TrustServerCertificate = true,
            ConnectTimeout = 5
        };

        private static SqlConnectionStringBuilder MasterFrom(SqlConnectionStringBuilder b)
        {
            b.InitialCatalog = "master";
            b.TrustServerCertificate = true;
            if (b.ConnectTimeout < 5) b.ConnectTimeout = 5;
            return b;
        }

        private static (string server, string conn) ReadAppSettings()
        {
            try
            {
                string path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
                if (!File.Exists(path)) return ("", "");

                using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
                string Get(string name) =>
                    doc.RootElement.TryGetProperty(name, out JsonElement e) ? (e.GetString() ?? "").Trim() : "";
                return (Get("Server"), Get("ConnectionString"));
            }
            catch
            {
                return ("", "");
            }
        }

        // ---------- 2) create database / tables ----------
        private static void RunSetupScript(SqlConnectionStringBuilder master)
        {
            using Stream? s = Assembly.GetExecutingAssembly().GetManifestResourceStream("SetupDatabase.sql");
            if (s == null) throw new InvalidOperationException("SetupDatabase.sql is missing from the application.");
            string script = new StreamReader(s).ReadToEnd();

            using SqlConnection con = new SqlConnection(master.ConnectionString);
            con.Open();

            // the script uses "GO" separators (SSMS style): run it batch by batch on one connection
            foreach (string batch in Regex.Split(script, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(batch)) continue;
                using SqlCommand cmd = new SqlCommand(batch, con) { CommandTimeout = 60 };
                cmd.ExecuteNonQuery();
            }
        }
    }
}
