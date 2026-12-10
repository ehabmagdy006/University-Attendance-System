IF DB_ID(N'UniversityAttendanceDB') IS NULL
BEGIN
    CREATE DATABASE UniversityAttendanceDB;
END
GO

USE UniversityAttendanceDB;
GO

IF OBJECT_ID(N'dbo.AuditLog', N'U') IS NOT NULL DROP TABLE dbo.AuditLog;
IF OBJECT_ID(N'dbo.AttendanceRecords', N'U') IS NOT NULL DROP TABLE dbo.AttendanceRecords;
IF OBJECT_ID(N'dbo.Enrollments', N'U') IS NOT NULL DROP TABLE dbo.Enrollments;
IF OBJECT_ID(N'dbo.Courses', N'U') IS NOT NULL DROP TABLE dbo.Courses;
IF OBJECT_ID(N'dbo.Students', N'U') IS NOT NULL DROP TABLE dbo.Students;
GO

CREATE TABLE Students (
    StudentID INT PRIMARY KEY,
    FullName NVARCHAR(100) NOT NULL,
    Department NVARCHAR(50) NOT NULL,
    AcademicLevel INT NOT NULL
);

CREATE TABLE Courses (
    CourseID INT PRIMARY KEY,
    CourseCode NVARCHAR(20) NOT NULL UNIQUE,
    CourseName NVARCHAR(100) NOT NULL
);

CREATE TABLE Enrollments (
    EnrollmentID INT IDENTITY(1,1) PRIMARY KEY,
    StudentID INT NOT NULL,
    CourseID INT NOT NULL,
    CONSTRAINT FK_Enrollments_Students FOREIGN KEY (StudentID)
        REFERENCES Students(StudentID) ON DELETE CASCADE,
    CONSTRAINT FK_Enrollments_Courses FOREIGN KEY (CourseID)
        REFERENCES Courses(CourseID) ON DELETE CASCADE,
    CONSTRAINT UQ_Enrollments_Student_Course UNIQUE (StudentID, CourseID)
);

CREATE TABLE AttendanceRecords (
    AttendanceID INT IDENTITY(1,1) PRIMARY KEY,
    EnrollmentID INT NOT NULL,
    AttendanceDate DATE NOT NULL,
    Status NVARCHAR(20) NOT NULL CHECK (Status IN (N'Present', N'Absent', N'Late')),
    CONSTRAINT FK_Attendance_Enrollments FOREIGN KEY (EnrollmentID)
        REFERENCES Enrollments(EnrollmentID) ON DELETE CASCADE
);

CREATE TABLE AuditLog (
    LogID INT IDENTITY(1,1) PRIMARY KEY,
    ActionText NVARCHAR(200) NOT NULL,
    ActionDate DATETIME NOT NULL DEFAULT GETDATE()
);
GO

INSERT INTO Students (StudentID, FullName, Department, AcademicLevel) VALUES
(101, N'Ahmed Ali', N'CS', 3),
(102, N'Sara Mohamed', N'CS', 3),
(103, N'Omar Adel', N'IS', 3);

INSERT INTO Courses (CourseID, CourseCode, CourseName) VALUES
(1, N'CS312', N'Modern Development Tools'),
(2, N'CS302', N'Computer Graphics');

INSERT INTO Enrollments (StudentID, CourseID) VALUES
(101, 1),
(102, 1),
(103, 1),
(101, 2),
(102, 2),
(103, 2);

INSERT INTO AttendanceRecords (EnrollmentID, AttendanceDate, Status) VALUES
(1, '2026-11-29', N'Present'),
(2, '2026-11-29', N'Absent'),
(3, '2026-11-29', N'Present'),
(4, '2026-11-28', N'Present'),
(5, '2026-11-28', N'Late'),
(6, '2026-11-28', N'Absent');

INSERT INTO AuditLog (ActionText) VALUES
(N'Database initialized with sample data.');
GO

SELECT * FROM Students;
SELECT * FROM Courses;
SELECT * FROM Enrollments;
SELECT * FROM AttendanceRecords;
SELECT * FROM AuditLog;