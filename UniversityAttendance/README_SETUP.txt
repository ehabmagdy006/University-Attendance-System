UNIVERSITY ATTENDANCE SYSTEM - SETUP
===================================

1) Open UniversityAttendance.slnx in Visual Studio.
2) The application targets .NET 10 Windows Forms.
3) The connection string is in DbHelper.cs:
   Server=WAAM\SQLEXPRESS;Database=UniversityAttendanceDB;Integrated Security=True;TrustServerCertificate=True;
   If your SQL Server instance has a different name, change only the Server value.

DATABASE
--------
- The database name is UniversityAttendanceDB.
- SQL_Upgrade.sql is the non-destructive upgrade script. It assumes the base tables
  from SQLmodernProject.sql already exist.
- Do NOT run SQLmodernProject.sql against an existing database: it drops and recreates
  the project tables.
- SQLmodernProject.sql now seeds exactly three students for a fresh database.
  It does not remove existing students from a database that was already created.
- The DoctorCourses table controls which courses appear for each doctor.
  Demo doctor ID 1 is assigned to course IDs 1 and 2 by SQL_Upgrade.sql.

DEMO LOGIN
----------
Admin:   admin@gmail.com   / 123
Doctor:  doctor@gmail.com  / 123
Student: student@gmail.com / 123

ATTENDANCE
----------
- Choose a course and date.
- Select Present, Absent, or Late for every student.
- Save writes all rows in one SQL transaction and records the action in AuditLog.
- A previously saved course/date is loaded so its statuses can be updated.

IMPLEMENTED PAGES
-----------------
- Admin: Manage Students and Manage Doctors (database CRUD/search).
- Doctor: My Courses search (own courses + enrolled students), Mark Attendance (with statistics). 'My Students' page and the separate statistics page were removed.
- Student: one page 'My Attendance / Statistics' (course + status filters, no ID search). Own data only, from the logged-in account.
- All page headers use the shared AdminDashboard-style blue branded header.

BUILD NOTE
----------
The project files were reviewed and patched, but a .NET SDK was not available in
the editing environment, so a local Visual Studio Build could not be run here.
Please run Build Solution in Visual Studio on Windows and share any compiler error
that appears.
