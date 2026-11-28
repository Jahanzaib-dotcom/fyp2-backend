using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    public partial class AttendanceRepository
    {
        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Updates visit progress ("I am Arrived" ➔ "Completed").
        // 📥 INPUT: subscriptionId, visitDate, visitStatus ('ARRIVED', 'APPROVED', 'COMPLETED'), notes, markedBy.
        // 💾 DATABASE: Updates or Inserts into Attendance table. Sets status = 'PRESENT' on complete.
        // 📤 OUTPUT: Number of rows affected (1).
        // ========================================================================
        public async Task<int> MarkVisit(int subscriptionId, DateTime visitDate, string visitStatus, string? status = null, string? notes = null, string? markedBy = null)
        {
            using IDbConnection conn = _db.CreateConnection();

            // Verify subscription exists, is ACTIVE, and is scheduled for visitDate
            var subInfo = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT status, schedule, start_date, visit_time, visit_end_time FROM Subscription WHERE subscription_id = @subscriptionId LIMIT 1;",
                new { subscriptionId });
            if (subInfo == null) return 0;
            string subStatus = (string)(subInfo.status ?? "");
            if (subStatus != "ACTIVE") return 0;
            string subSchedule = (string)(subInfo.schedule ?? "");
            if (!IsScheduledForDate(subSchedule, visitDate)) return -2;
            if (subInfo.start_date != null && Convert.ToDateTime(subInfo.start_date).Date > visitDate.Date) return -3;

            // Check if arriving or completing after the scheduled slot time (Late Arrival)
            var slotEnd = ParseSlotTime((string?)subInfo.visit_end_time);
            var slotStart = ParseSlotTime((string?)subInfo.visit_time);
            TimeSpan lateThreshold = slotEnd ?? slotStart ?? new TimeSpan(23, 59, 59);
            bool isLate = visitDate.Date == DateTime.Today && DateTime.Now.TimeOfDay > lateThreshold;

            string effectiveVisitStatus = visitStatus;
            string? effectiveNotes = notes;

            if (isLate)
            {
                if (visitStatus == "APPROVED")
                {
                    effectiveVisitStatus = "LATE";
                    if (string.IsNullOrWhiteSpace(notes)) effectiveNotes = "Delivered late (after scheduled time slot)";
                }
                else if (visitStatus == "ARRIVED")
                {
                    if (string.IsNullOrWhiteSpace(notes)) effectiveNotes = "Arrived late (after scheduled time slot)";
                }
                else if (visitStatus == "COMPLETED")
                {
                    if (string.IsNullOrWhiteSpace(notes)) effectiveNotes = "Delivered late (after scheduled time slot)";
                }
            }

            // 1. Determine attendance status: If Approved or LATE, attendance is PRESENT. If Declined, TIMEOUT_ABSENT, or MISSED_SLOT, ABSENT. If ARRIVED, ARRIVAL_APPROVED, or COMPLETED, PENDING (awaiting resident confirmation).
            string finalStatus = status ?? ((effectiveVisitStatus == "APPROVED" || effectiveVisitStatus == "LATE" || effectiveVisitStatus == "APPROVED_LATE") ? "PRESENT" : (effectiveVisitStatus == "DECLINED" || effectiveVisitStatus == "TIMEOUT_ABSENT" || effectiveVisitStatus == "MISSED_SLOT" ? "ABSENT" : "PENDING"));
            string finalMarkedBy = !string.IsNullOrWhiteSpace(markedBy) ? markedBy.ToUpperInvariant() : "PROVIDER";
            if (finalMarkedBy != "PROVIDER" && finalMarkedBy != "RESIDENT" && finalMarkedBy != "NEIGHBOUR" && finalMarkedBy != "SYSTEM")
            {
                finalMarkedBy = "PROVIDER";
            }

            // 2. Check if a record already exists for this date
            string checkSql = "SELECT attendance_id FROM Attendance WHERE subscription_id = @subscriptionId AND attendance_date = @visitDate LIMIT 1;";
            int? existingId = await conn.ExecuteScalarAsync<int?>(checkSql, new { subscriptionId, visitDate = visitDate.Date });

            if (existingId.HasValue && existingId.Value > 0)
            {
                // UPDATE existing record
                string updateSql = @"
                    UPDATE Attendance 
                    SET visit_status = @visitStatus,
                        status = @finalStatus,
                        notes = COALESCE(@notes, notes),
                        marked_by = @finalMarkedBy,
                        marked_at = NOW(),
                        requested_quantity = IF(@visitStatus = 'COMPLETED', NULL, requested_quantity),
                        requested_is_skipped = IF(@visitStatus = 'COMPLETED', NULL, requested_is_skipped),
                        requested_notes = IF(@visitStatus = 'COMPLETED', NULL, requested_notes),
                        requested_at = IF(@visitStatus = 'COMPLETED', NULL, requested_at)
                    WHERE attendance_id = @attendanceId;
                ";
                return await conn.ExecuteAsync(updateSql, new
                {
                    attendanceId = existingId.Value,
                    visitStatus = effectiveVisitStatus,
                    finalStatus,
                    notes = effectiveNotes,
                    finalMarkedBy
                });
            }
            else
            {
                // INSERT new record
                string insertSql = @"
                    INSERT INTO Attendance (subscription_id, attendance_date, status, visit_status, notes, marked_by, marked_at)
                    VALUES (@subscriptionId, @visitDate, @finalStatus, @visitStatus, @notes, @finalMarkedBy, NOW());
                ";
                return await conn.ExecuteAsync(insertSql, new
                {
                    subscriptionId,
                    visitDate = visitDate.Date,
                    finalStatus,
                    visitStatus = effectiveVisitStatus,
                    notes = effectiveNotes,
                    finalMarkedBy
                });
            }
        }
    }
}
