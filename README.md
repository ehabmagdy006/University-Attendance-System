[README.md](https://github.com/user-attachments/files/36269016/README.md)
# University Attendance System

A Windows Forms desktop application (C# / .NET 10, SQL Server) for managing university attendance, with a built-in TCP client/server for live check-in.

> CS312 – Modern Development Tools · Final Integrated Project

---

## A. Problem Definition & Requirements

### Project Description
University Attendance System lets administrators manage students and doctors, lets doctors record and review attendance for their courses, and lets students see their own attendance statistics. Students can also check in live over the network.

### Problem Definition
Tracking attendance on paper is slow, error-prone and hard to summarize. Doctors lose time collecting sheets, students cannot see their absence rate, and administrators have no single place that holds the data.

### Project Objectives
- Store students, doctors, courses, enrollments and attendance in one database.
- Let doctors mark attendance quickly and safely (all-or-nothing saving).
- Give students and doctors statistics and charts.
- Allow live check-in over a TCP connection.
- Keep the interface responsive during long or network operations.

### Target Users & Main Actors
| Actor | What they do |
|---|---|
| **Admin** | Manages students and doctors, exports the attendance report |
| **Doctor** | Views own courses, marks attendance, runs the TCP attendance server |
| **Student** | Views own attendance/statistics, checks in through the TCP client |

### Main Functional Requirements
1. Login with role-based access (Admin / Doctor / Student); passwords stored as SHA-256 hashes.
2. Admin: add / edit / delete / search students and doctors (with validation).
3. Doctor: search own courses and enrolled students; mark Present / Absent / Late per date.
4. Student: view own attendance with course/status filters and charts.
5. Export all attendance to CSV in the background (progress + cancel).
6. TCP server/client for live check-in with several clients at once.

---

## B. Technical Documentation

### Main Modules & Features
| Module | Files |
|---|---|
| Login & navigation | `LoginForm`, `Nav`, `Session` |
| Admin | `AdminDashboard`, `ManageStudentsForm`, `ManageDoctorsForm`, `AttendanceExportForm` |
| Doctor | `DoctorDashboard`, `DoctorCoursesForm`, `MarkAttendance`, `AttendanceServerForm` |
| Student | `StudentDashboardForm`, `MyAttendanceForm`, `AttendanceClientForm` |
| Data access | `DbHelper` (ADO.NET), `DbSetup` (auto setup), `Database/SetupDatabase.sql` |
| Graphics (GDI+) | `Gfx` (gradient headers), `AttendanceSummaryPanel` (custom-painted statistics/bars) |
| Models | `Student`, `Doctor` |

Highlights: DataGridView + data binding, search/filter, input validation, **SQL transactions** (saving attendance, adding/deleting students and doctors), friendly SQL error messages, global exception handler.

### Technologies Used
C# · .NET 10 Windows Forms · ADO.NET (`Microsoft.Data.SqlClient`) · SQL Server · GDI+ · `System.Net.Sockets` (TCP) · `async/await`, `Task`, `CancellationToken`.

### Build & Run Instructions
**Requirements:** Windows, Visual Studio 2022/2026 with the **.NET desktop development** workload and the **.NET 10 SDK**, and SQL Server 2017 or newer (Express, LocalDB or full).

1. Open `UniversityAttendance.sln` (or `.slnx`) in Visual Studio.
2. Build → **Build Solution** (NuGet packages restore automatically).
3. Press **F5**.
4. Log in with a demo account:

| Role | Username | Password |
|---|---|---|
| Admin | admin@gmail.com | 123 |
| Doctor | doctor@gmail.com | 123 |
| Student | student@gmail.com | 123 |

### Database Setup Instructions
**Nothing has to be done by hand.** On startup the application:
1. looks for a SQL Server, in this order:
   1. environment variable `UNIVERSITY_ATTENDANCE_CONNECTION` (a full connection string),
   2. `appsettings.json` next to the `.exe` (`"Server"` or `"ConnectionString"`),
   3. auto-detect: `.\SQLEXPRESS`, `(localdb)\MSSQLLocalDB`, `localhost`;
2. creates the database `UniversityAttendanceDB`, all tables and the demo data if they are missing (`Database/SetupDatabase.sql`, safe to run repeatedly, never drops anything).

If your server has another name, edit `appsettings.json`:
```json
{ "Server": "MYPC\\SQLEXPRESS", "ConnectionString": "" }
```
For SQL authentication use `ConnectionString`, e.g. `Server=MYPC;User Id=sa;Password=...;TrustServerCertificate=True;`.

You can also run `Database/SetupDatabase.sql` manually in SSMS.

### Server Startup Instructions
1. Log in as **Doctor** (`doctor@gmail.com`).
2. Click **Attendance Server (Live Check-in)**.
3. Choose a port (default **5000**) and click **Start Server**. The log shows the IP addresses clients can use.
4. Use **Broadcast** to send a message to every connected student. **Stop Server** disconnects everyone cleanly.

### Client Connection Instructions
1. Start another instance of the application and log in as **Student** (`student@gmail.com`).
2. Click **Live Check-in (Network)**.
3. Enter the server host and port, click **Connect**.
4. Pick a course and click **Check In** – the server records *Present* for today in the database and replies.
5. Repeat from additional instances to test several clients at the same time.

### Required IP Address & Port Configuration
| Setting | Value |
|---|---|
| Port | `5000` (changeable on both forms) |
| Server and client on the same PC | Host `127.0.0.1` |
| Client on another PC (same network) | Host = server PC's IPv4 address (shown in the server log) |
| Firewall | Allow inbound TCP on the chosen port on the server PC |

### Multithreading & Asynchronous Programming Features
- **Export Report** (Admin): runs on a background thread with `Task.Run`; reports progress through `IProgress<int>`; can be **cancelled** with `CancellationTokenSource`; a shared counter is protected with `lock`; the form never freezes.
- All server/client network operations use `async/await` (`AcceptTcpClientAsync`, `ReadLineAsync`, `WriteLineAsync`, `ConnectAsync`).
- Database work inside the server runs on `Task.Run` so the server window stays responsive.
- UI controls updated from background code use `InvokeRequired` / `Invoke` (thread-safe updates).

### Network Application Features
- **TCP Server** (Doctor): `TcpListener`, accept loop, one independent async handler per client, Start/Stop, live log, client counter, broadcast.
- **TCP Client** (Student): connect/disconnect, continuous receive loop, send messages and check-in requests.
- **Two-way communication** and **multi-client** support (client list protected by `lock`, per-client `SemaphoreSlim` for sending).
- Simple text protocol (one line per message): `CHECKIN|studentId|courseId` → `OK|…` / `ERROR|…`; other text → `ECHO|…`; server messages → `BROADCAST|…`.
- **Error handling:** connection refused, server stopped while clients are connected, client dropped, invalid or unenrolled check-in, and database errors are all reported without crashing.

---

## Project Structure
```
UniversityAttendance/
├── Database/SetupDatabase.sql   # one idempotent setup script
├── appsettings.json             # optional SQL Server name
├── *.cs / *.Designer.cs / *.resx
├── UniversityAttendance.sln / .slnx / .csproj
└── README.md
```
