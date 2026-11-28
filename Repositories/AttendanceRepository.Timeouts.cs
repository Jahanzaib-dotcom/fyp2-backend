using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    public partial class AttendanceRepository
    {
        // ========================================================================
        // 📌 ATTENDANCE TIMEOUT PROCESSOR
        // Rule 1: If resident did not confirm arrival/completion in 5 min -> mark RESIDENT absent.
        // Rule 2: If provider did not arrive during scheduled time slot -> mark PROVIDER absent.
        // ========================================================================
        public async Task ProcessAttendanceTimeouts(int? targetSubscriptionId = null)
        {
            using IDbConnection conn = _db.CreateConnection();
            DateTime today = DateTime.Today;
            TimeSpan nowTime = DateTime.Now.TimeOfDay;

            // 1. Resident / Neighbour Confirmation Timeout (5 Minutes = 300 Seconds)
            string residentTimeoutSql = @"
                UPDATE Attendance a
                JOIN Subscription s ON a.subscription_id = s.subscription_id
                LEFT JOIN OutOfStation oos ON oos.user_id = s.resident_id 
                    AND oos.action = 'ALTERNATE' 
                    AND oos.status = 'ACTIVE' 
                    AND @today BETWEEN oos.start_date AND oos.end_date
                SET a.status = 'ABSENT',
                    a.visit_status = 'TIMEOUT_ABSENT',
                    a.marked_by = CASE WHEN oos.oos_id IS NOT NULL THEN 'NEIGHBOUR' ELSE 'RESIDENT' END,
                    a.notes = CASE WHEN oos.oos_id IS NOT NULL 
                                   THEN 'Neighbour absent (no confirmation within 5 minutes)' 
                                   ELSE 'Resident absent (no confirmation within 5 minutes)' END,
                    a.updated_at = NOW()
                WHERE a.attendance_date = @today
                  AND a.visit_status IN ('ARRIVED', 'COMPLETED')
                  AND a.status = 'PENDING'
                  AND TIMESTAMPDIFF(SECOND, a.marked_at, NOW()) >= 300
                  AND (@targetSubscriptionId IS NULL OR a.subscription_id = @targetSubscriptionId);
            ";
            await conn.ExecuteAsync(residentTimeoutSql, new { today, targetSubscriptionId });

            // 2. Provider Absence & Late Status Processing
            // Business Rule:
            // - DURING TODAY: If the time slot has passed (nowTime > endTime), the provider is RUNNING LATE (DELAYED).
            //   They can still arrive and deliver service (e.g. at 11 PM for a 7 PM slot), so today is NEVER marked ABSENT before midnight!
            // - NEW DAY TRANSITION: Absence is ONLY marked when the clock hits a new day (attendance_date < today)
            //   and the visitor never arrived or completed on that scheduled day.

            // 2a. Settle past scheduled days as ABSENT when the day is over (clock hit new day)
            await conn.ExecuteAsync(@"
                UPDATE Attendance
                SET status = 'ABSENT',
                    visit_status = 'MISSED_SLOT',
                    marked_by = 'PROVIDER',
                    notes = 'Provider absent (did not arrive)',
                    updated_at = NOW()
                WHERE attendance_date < @today
                  AND status = 'PENDING'
                  AND visit_status IN ('SCHEDULED', 'UPCOMING', 'NAVIGATING', 'REQUESTED', 'DELAYED')
                  AND (is_skipped IS NULL OR is_skipped = 0);
            ", new { today });

            // 2b. For today: If the scheduled slot has ended but the day is still ongoing, mark DELAYED (Running Late).
            // The provider is NOT marked ABSENT and can still arrive and deliver throughout today.
            string activeSubsSql = @"
                SELECT s.subscription_id, s.schedule, s.visit_time, s.visit_end_time, s.status, s.resident_id, s.provider_id
                FROM Subscription s
                WHERE s.status = 'ACTIVE'
                  AND (s.start_date IS NULL OR s.start_date <= @today)
                  AND (@targetSubscriptionId IS NULL OR s.subscription_id = @targetSubscriptionId);
            ";
            var activeSubs = (await conn.QueryAsync<dynamic>(activeSubsSql, new { today, targetSubscriptionId })).ToList();

            foreach (var sub in activeSubs)
            {
                int subId = (int)sub.subscription_id;
                string? sched = (string?)sub.schedule;
                string? endTimeStr = (string?)sub.visit_end_time;
                string? startTimeStr = (string?)sub.visit_time;

                if (!IsScheduledForDate(sched, today))
                    continue;

                // Check if resident paused this subscription for today
                bool isPausedByOos = await conn.ExecuteScalarAsync<int>(@"
                    SELECT COUNT(1) 
                    FROM OutOfStation oos 
                    JOIN Subscription s ON s.subscription_id = @subId
                    WHERE oos.user_id = s.resident_id 
                      AND oos.action = 'PAUSE' 
                      AND oos.status = 'ACTIVE' 
                      AND @today BETWEEN oos.start_date AND oos.end_date;
                ", new { subId, today }) > 0;

                if (isPausedByOos)
                    continue;

                // Check if provider paused services for today
                bool isProvPaused = await conn.ExecuteScalarAsync<int>(@"
                    SELECT COUNT(1)
                    FROM OutOfStation oos
                    JOIN ServiceProvider sp ON oos.user_id = sp.user_id
                    JOIN Subscription s ON s.provider_id = sp.provider_id
                    WHERE s.subscription_id = @subId
                      AND oos.user_role = 'PROVIDER'
                      AND oos.action = 'PAUSE'
                      AND oos.status = 'ACTIVE'
                      AND @today BETWEEN oos.start_date AND oos.end_date;
                ", new { subId, today }) > 0;

                if (isProvPaused)
                    continue;

                var endTime = ParseSlotTime(endTimeStr);
                var startTime = ParseSlotTime(startTimeStr);
                TimeSpan threshold = endTime ?? startTime ?? new TimeSpan(23, 59, 59);

                // If current time has passed the end of the scheduled visit slot, flag as DELAYED (Running Late), NOT Absent!
                if (nowTime > threshold)
                {
                    var att = await conn.QueryFirstOrDefaultAsync<dynamic>(
                        "SELECT attendance_id, status, visit_status, is_skipped FROM Attendance WHERE subscription_id = @subId AND attendance_date = @today LIMIT 1;",
                        new { subId, today });

                    if (att == null)
                    {
                        // Provider has not arrived yet for today's slot: mark DELAYED (Running Late), keeping PENDING so they can still arrive
                        await conn.ExecuteAsync(@"
                            INSERT INTO Attendance (subscription_id, attendance_date, status, visit_status, notes, marked_by, marked_at)
                            VALUES (@subId, @today, 'PENDING', 'DELAYED', 'Scheduled slot passed (Running Late)', 'SYSTEM', NOW());
                        ", new { subId, today });
                    }
                    else
                    {
                        string curVisit = (string)(att.visit_status ?? "SCHEDULED");
                        string curStatus = (string)(att.status ?? "PENDING");
                        int isSkipped = 0;
                        try { if (att.is_skipped != null) isSkipped = Convert.ToInt32(att.is_skipped); } catch {}

                        if (isSkipped == 0 && curStatus == "PENDING" &&
                            (curVisit == "SCHEDULED" || curVisit == "UPCOMING" || curVisit == "REQUESTED"))
                        {
                            int attId = (int)att.attendance_id;
                            await conn.ExecuteAsync(@"
                                UPDATE Attendance
                                SET visit_status = 'DELAYED',
                                    notes = 'Scheduled slot passed (Running Late)',
                                    updated_at = NOW()
                                WHERE attendance_id = @attId;
                            ", new { attId });
                        }
                    }
                }
            }
        }
    }
}
