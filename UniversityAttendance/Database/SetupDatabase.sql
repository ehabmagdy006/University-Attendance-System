/* =====================================================================
   SetupDatabase.sql  -  UniversityAttendanceDB
   ONE script that builds everything. Safe to run any number of times:
   nothing is dropped and nothing is duplicated.
   - The application runs this script automatically at startup.
   - You can also run it manually in SSMS / Azure Data Studio.
   Requires SQL Server 2017 or newer (STRING_AGG).
   ===================================================================== */
IF DB_ID(N'UniversityAttendanceDB') IS NULL
    CREATE DATABASE UniversityAttendanceDB;
GO

USE UniversityAttendanceDB;
GO

/* ---------- Tables ---------- */
IF OBJECT_ID(N'dbo.Students', N'U') IS NULL
CREATE TABLE dbo.Students (
    StudentID     INT PRIMARY KEY,
    FullName      NVARCHAR(100) NOT NULL,
    Department    NVARCHAR(50)  NOT NULL,
    AcademicLevel INT           NOT NULL,
    Email         NVARCHAR(100) NULL
);
GO

IF COL_LENGTH('dbo.Students', 'Email') IS NULL      -- databases created by older versions
    ALTER TABLE dbo.Students ADD Email NVARCHAR(100) NULL;
GO

IF OBJECT_ID(N'dbo.Courses', N'U') IS NULL
CREATE TABLE dbo.Courses (
    CourseID   INT PRIMARY KEY,
    CourseCode NVARCHAR(20)  NOT NULL UNIQUE,
    CourseName NVARCHAR(100) NOT NULL
);
GO

IF OBJECT_ID(N'dbo.Enrollments', N'U') IS NULL
CREATE TABLE dbo.Enrollments (
    EnrollmentID INT IDENTITY(1,1) PRIMARY KEY,
    StudentID    INT NOT NULL,
    CourseID     INT NOT NULL,
    CONSTRAINT FK_Enrollments_Students FOREIGN KEY (StudentID)
        REFERENCES dbo.Students(StudentID) ON DELETE CASCADE,
    CONSTRAINT FK_Enrollments_Courses FOREIGN KEY (CourseID)
        REFERENCES dbo.Courses(CourseID) ON DELETE CASCADE,
    CONSTRAINT UQ_Enrollments_Student_Course UNIQUE (StudentID, CourseID)
);
GO

IF OBJECT_ID(N'dbo.AttendanceRecords', N'U') IS NULL
CREATE TABLE dbo.AttendanceRecords (
    AttendanceID   INT IDENTITY(1,1) PRIMARY KEY,
    EnrollmentID   INT NOT NULL,
    AttendanceDate DATE NOT NULL,
    Status         NVARCHAR(20) NOT NULL CHECK (Status IN (N'Present', N'Absent', N'Late')),
    CONSTRAINT FK_Attendance_Enrollments FOREIGN KEY (EnrollmentID)
        REFERENCES dbo.Enrollments(EnrollmentID) ON DELETE CASCADE
);
GO

/* only one attendance record per student/course/day */
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints
               WHERE name = N'UQ_Attendance_Enrollment_Date'
                 AND parent_object_id = OBJECT_ID(N'dbo.AttendanceRecords'))
    ALTER TABLE dbo.AttendanceRecords
        ADD CONSTRAINT UQ_Attendance_Enrollment_Date UNIQUE (EnrollmentID, AttendanceDate);
GO

IF OBJECT_ID(N'dbo.AuditLog', N'U') IS NULL
CREATE TABLE dbo.AuditLog (
    LogID      INT IDENTITY(1,1) PRIMARY KEY,
    ActionText NVARCHAR(200) NOT NULL,
    ActionDate DATETIME NOT NULL DEFAULT GETDATE()
);
GO

IF OBJECT_ID(N'dbo.Doctors', N'U') IS NULL
CREATE TABLE dbo.Doctors (
    DoctorID       INT PRIMARY KEY,
    FullName       NVARCHAR(100) NOT NULL,
    Email          NVARCHAR(100) NOT NULL UNIQUE,
    Department     NVARCHAR(50)  NOT NULL,
    Specialization NVARCHAR(100) NOT NULL
);
GO

IF OBJECT_ID(N'dbo.DoctorCourses', N'U') IS NULL
CREATE TABLE dbo.DoctorCourses (
    DoctorCourseID INT IDENTITY(1,1) PRIMARY KEY,
    DoctorID INT NOT NULL,
    CourseID INT NOT NULL,
    CONSTRAINT FK_DoctorCourses_Doctors FOREIGN KEY (DoctorID)
        REFERENCES dbo.Doctors(DoctorID) ON DELETE CASCADE,
    CONSTRAINT FK_DoctorCourses_Courses FOREIGN KEY (CourseID)
        REFERENCES dbo.Courses(CourseID) ON DELETE CASCADE,
    CONSTRAINT UQ_DoctorCourses UNIQUE (DoctorID, CourseID)
);
GO

/* Users (login). Passwords are stored as SHA-256 hashes, never as plain text */
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
CREATE TABLE dbo.Users (
    UserID       INT IDENTITY(1,1) PRIMARY KEY,
    Username     NVARCHAR(100) NOT NULL UNIQUE,
    PasswordHash VARBINARY(32) NOT NULL,
    Role         NVARCHAR(20)  NOT NULL CHECK (Role IN (N'Admin', N'Doctor', N'Student')),
    RelatedID    INT NULL      -- DoctorID for Doctor, StudentID for Student
);
GO

/* ---------- Sample data (only inserted when missing) ---------- */

/* courses + students + enrollments + attendance: only for a brand-new empty database */
IF NOT EXISTS (SELECT 1 FROM dbo.Courses) AND NOT EXISTS (SELECT 1 FROM dbo.Students)
BEGIN
    INSERT INTO dbo.Courses (CourseID, CourseCode, CourseName) VALUES
    (1, N'CS312', N'Modern Development Tools'),
    (2, N'CS302', N'Computer Graphics');

    INSERT INTO dbo.Students (StudentID, FullName, Department, AcademicLevel, Email) VALUES
    (101, N'Ahmed Ali',    N'CS', 3, N'student@gmail.com'),
    (102, N'Sara Mohamed', N'CS', 3, NULL),
    (103, N'Omar Adel',    N'IS', 3, NULL);

    INSERT INTO dbo.Enrollments (StudentID, CourseID) VALUES
    (101, 1), (102, 1), (103, 1),
    (101, 2), (102, 2), (103, 2);

    INSERT INTO dbo.AttendanceRecords (EnrollmentID, AttendanceDate, Status)
    SELECT e.EnrollmentID, CAST(v.D AS DATE), v.S
    FROM (VALUES
        (101, 1, '20261129', N'Present'),
        (102, 1, '20261129', N'Absent'),
        (103, 1, '20261129', N'Present'),
        (101, 2, '20261128', N'Present'),
        (102, 2, '20261128', N'Late'),
        (103, 2, '20261128', N'Absent')
    ) AS v(StudentID, CourseID, D, S)
    JOIN dbo.Enrollments e ON e.StudentID = v.StudentID AND e.CourseID = v.CourseID;

    INSERT INTO dbo.AuditLog (ActionText) VALUES (N'Database initialized with sample data.');
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Doctors WHERE DoctorID = 1)
    INSERT INTO dbo.Doctors (DoctorID, FullName, Email, Department, Specialization)
    VALUES (1, N'Doctor Demo', N'doctor@gmail.com', N'Computer Science', N'Software Engineering');
GO

IF EXISTS (SELECT 1 FROM dbo.Doctors WHERE DoctorID = 1)
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.Courses WHERE CourseID = 1)
       AND NOT EXISTS (SELECT 1 FROM dbo.DoctorCourses WHERE DoctorID = 1 AND CourseID = 1)
        INSERT INTO dbo.DoctorCourses (DoctorID, CourseID) VALUES (1, 1);

    IF EXISTS (SELECT 1 FROM dbo.Courses WHERE CourseID = 2)
       AND NOT EXISTS (SELECT 1 FROM dbo.DoctorCourses WHERE DoctorID = 1 AND CourseID = 2)
        INSERT INTO dbo.DoctorCourses (DoctorID, CourseID) VALUES (1, 2);
END
GO

UPDATE dbo.Students SET Email = N'student@gmail.com'
WHERE StudentID = 101 AND Email IS NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.Students WHERE Email = N'student@gmail.com');
GO

/* default password for the three demo accounts is: 123 */
IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'admin@gmail.com')
    INSERT INTO dbo.Users (Username, PasswordHash, Role, RelatedID)
    VALUES (N'admin@gmail.com', HASHBYTES('SHA2_256', N'123'), N'Admin', NULL);

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'doctor@gmail.com')
    INSERT INTO dbo.Users (Username, PasswordHash, Role, RelatedID)
    VALUES (N'doctor@gmail.com', HASHBYTES('SHA2_256', N'123'), N'Doctor', 1);

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'student@gmail.com')
   AND EXISTS (SELECT 1 FROM dbo.Students WHERE StudentID = 101)
    INSERT INTO dbo.Users (Username, PasswordHash, Role, RelatedID)
    VALUES (N'student@gmail.com', HASHBYTES('SHA2_256', N'123'), N'Student', 101);
GO
