using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    // ============================================================================
    // 📅 ATTENDANCE REPOSITORY (Core)
    // Manages:
    // 1. Calendar records (Green check = PRESENT, Red X = ABSENT, Blue = OUT_OF_STATION)
    // 2. Real-time visit workflow (Upcoming -> Arrived -> Approved -> Completed)
    // 3. Resident day skip or quantity adjustment
    //
    // Modular Sub-files:
    // - AttendanceRepository.Timeouts.cs: ProcessAttendanceTimeouts & midnight settlement
    // - AttendanceRepository.Queries.cs: GetBySubscription, GetTodayJobsForProvider, GetJobsForResident
    // - AttendanceRepository.Visits.cs: MarkVisit & late arrival handling
    // - AttendanceRepository.Adjustments.cs: AdjustDay, RequestAdjustment, RespondAdjustment, SaveInstructions
    // ============================================================================
    public partial class AttendanceRepository
    {
        private readonly SqlConnectionFactory _db;

        public AttendanceRepository(SqlConnectionFactory db)
        {
            _db = db;
        }

        private class AttendanceRequestRow
        {
            public int AttendanceId { get; set; }
            public string? Status { get; set; }
            public string? VisitStatus { get; set; }
            public decimal? Quantity { get; set; }
            public int? IsSkipped { get; set; }
            public string? Notes { get; set; }
            public decimal? RequestedQuantity { get; set; }
            public int? RequestedIsSkipped { get; set; }
            public string? RequestedNotes { get; set; }
        }

        // ========================================================================
        // 📌 HELPER: Checks if a date falls within a subscription's schedule string
        // ========================================================================
        public static bool IsScheduledForDate(string? schedule, DateTime date)
        {
            if (string.IsNullOrWhiteSpace(schedule) || schedule.Equals("Daily", StringComparison.OrdinalIgnoreCase))
                return true;

            string dayName = date.ToString("dddd"); // e.g. "Tuesday"
            string shortDay = date.ToString("ddd");   // e.g. "Tue"

            var parts = schedule.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var part in parts)
            {
                if (part.Equals("Daily", StringComparison.OrdinalIgnoreCase)) return true;
                if (part.Equals(dayName, StringComparison.OrdinalIgnoreCase)) return true;
                if (part.Equals(shortDay, StringComparison.OrdinalIgnoreCase)) return true;
                if (part.Equals("Weekdays", StringComparison.OrdinalIgnoreCase) && date.DayOfWeek != DayOfWeek.Saturday && date.DayOfWeek != DayOfWeek.Sunday) return true;
                if (part.Equals("Weekends", StringComparison.OrdinalIgnoreCase) && (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday)) return true;
            }
            return false;
        }

        // ========================================================================
        // 📌 HELPER: Parses time strings like "06:00:00", "07:00 AM", or "19:00" into TimeSpan
        // ========================================================================
        public static TimeSpan? ParseSlotTime(string? timeStr)
        {
            if (string.IsNullOrWhiteSpace(timeStr)) return null;
            timeStr = timeStr.Trim();
            if (TimeSpan.TryParse(timeStr, out var ts)) return ts;
            if (DateTime.TryParse(timeStr, out var dt)) return dt.TimeOfDay;
            return null;
        }
    }
}
