/* =====================================================================
   SQL_Upgrade.sql  -  UniversityAttendanceDB
   Safe to run more than once (nothing is dropped, nothing is duplicated).
   Run this AFTER SQLmodernProject.sql, in SSMS, connected to WAAM\SQLEXPRESS
   ===================================================================== */
USE UniversityAttendanceDB;
GO

/* 1) Email column for Students */
IF COL_LENGTH('dbo.Students', 'Email') IS NULL
    ALTER TABLE dbo.Students ADD Email NVARCHAR(100) NULL;
GO

/* 2) Doctors */
IF OBJECT_ID(N'dbo.Doctors', N'U') IS NULL
CREATE TABLE dbo.Doctors (
    DoctorID       INT PRIMARY KEY,
    FullName       NVARCHAR(100) NOT NULL,
    Email          NVARCHAR(100) NOT NULL UNIQUE,
    Department     NVARCHAR(50)  NOT NULL,
    Specialization NVARCHAR(100) NOT NULL
);
GO

/* 3) Which doctor teaches which course */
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

/* 4) Users (login). Password is stored as a SHA-256 hash, not as plain text */
IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
CREATE TABLE dbo.Users (
    UserID       INT IDENTITY(1,1) PRIMARY KEY,
    Username     NVARCHAR(100) NOT NULL UNIQUE,
    PasswordHash VARBINARY(32) NOT NULL,
    Role         NVARCHAR(20)  NOT NULL CHECK (Role IN (N'Admin', N'Doctor', N'Student')),
    RelatedID    INT NULL      -- DoctorID for Doctor, StudentID for Student
);
GO

/* 5) Only one attendance record per student/course/day */
IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'UQ_Attendance_Enrollment_Date'
                 AND object_id = OBJECT_ID(N'dbo.AttendanceRecords'))
    ALTER TABLE dbo.AttendanceRecords
        ADD CONSTRAINT UQ_Attendance_Enrollment_Date UNIQUE (EnrollmentID, AttendanceDate);
GO

/* 6) Sample data */
IF NOT EXISTS (SELECT 1 FROM dbo.Doctors WHERE DoctorID = 1)
    INSERT INTO dbo.Doctors (DoctorID, FullName, Email, Department, Specialization)
    VALUES (1, N'Doctor Demo', N'doctor@gmail.com', N'Computer Science', N'Software Engineering');

UPDATE dbo.Doctors SET Department = N'Computer Science'
WHERE DoctorID = 1 AND Department = N'CS';

IF NOT EXISTS (SELECT 1 FROM dbo.DoctorCourses WHERE DoctorID = 1 AND CourseID = 1)
    INSERT INTO dbo.DoctorCourses (DoctorID, CourseID) VALUES (1, 1);
IF NOT EXISTS (SELECT 1 FROM dbo.DoctorCourses WHERE DoctorID = 1 AND CourseID = 2)
    INSERT INTO dbo.DoctorCourses (DoctorID, CourseID) VALUES (1, 2);

UPDATE dbo.Students SET Email = N'student@gmail.com' WHERE StudentID = 101 AND Email IS NULL;

/* default password for all three demo accounts is: 123 */
IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'admin@gmail.com')
    INSERT INTO dbo.Users (Username, PasswordHash, Role, RelatedID)
    VALUES (N'admin@gmail.com', HASHBYTES('SHA2_256', N'123'), N'Admin', NULL);
IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'doctor@gmail.com')
    INSERT INTO dbo.Users (Username, PasswordHash, Role, RelatedID)
    VALUES (N'doctor@gmail.com', HASHBYTES('SHA2_256', N'123'), N'Doctor', 1);
IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'student@gmail.com')
    INSERT INTO dbo.Users (Username, PasswordHash, Role, RelatedID)
    VALUES (N'student@gmail.com', HASHBYTES('SHA2_256', N'123'), N'Student', 101);
GO

SELECT * FROM dbo.Doctors;
SELECT * FROM dbo.DoctorCourses;
SELECT UserID, Username, Role, RelatedID FROM dbo.Users;
GO
