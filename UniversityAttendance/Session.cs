namespace University_Attendance_System
{
    // Remembers who is logged in (role + DoctorID / StudentID from the Users table).
    internal static class Session
    {
        public static string Role { get; set; } = "";
        public static int? RelatedId { get; set; }

        public static void Clear()
        {
            Role = "";
            RelatedId = null;
        }
    }
}
