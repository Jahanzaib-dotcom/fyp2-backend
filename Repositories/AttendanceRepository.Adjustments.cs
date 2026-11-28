using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    public partial class AttendanceRepository
    {
        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Resident modifies a single day (change quantity or skip day).
        // 📥 INPUT: subscriptionId, date, isSkipped, quantity, notes.
        // 💾 DATABASE: Updates that day in Attendance table.
        // 📤 OUTPUT: Number of rows affected (1).
        // ========================================================================
        public async Task<int> AdjustDay(int subscriptionId, DateTime date, bool isSkipped, decimal? quantity, string? notes)
        {
            if (date.Date < DateTime.Today)
                throw new InvalidOperationException("Past dates cannot be changed.");

            using IDbConnection conn = _db.CreateConnection();

            // Verify subscription exists, is ACTIVE, and is scheduled for date
            var subInfo = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT status, schedule, start_date FROM Subscription WHERE subscription_id = @subscriptionId LIMIT 1;",
                new { subscriptionId });
            if (subInfo == null) return 0;
            string subStatus = (string)(subInfo.status ?? "");
            if (subStatus != "ACTIVE") return 0;
            string subSchedule = (string)(subInfo.schedule ?? "");
            if (!IsScheduledForDate(subSchedule, date)) return -2;
            if (subInfo.start_date != null && Convert.ToDateTime(subInfo.start_date).Date > date.Date) return -3;

            string status = isSkipped ? "ABSENT" : "PENDING";

            // Check if record exists for this date
            string checkSql = "SELECT attendance_id FROM Attendance WHERE subscription_id = @subscriptionId AND attendance_date = @date LIMIT 1;";
            int? existingId = await conn.ExecuteScalarAsync<int?>(checkSql, new { subscriptionId, date = date.Date });

            if (existingId.HasValue && existingId.Value > 0)
            {
                string updateSql = @"
                    UPDATE Attendance 
                    SET is_skipped = @isSkipped,
                        quantity = @quantity,
                        status = @status,
                        notes = COALESCE(@notes, notes),
                        marked_by = 'RESIDENT',
                        marked_at = NOW()
                    WHERE attendance_id = @attendanceId;
                ";
                return await conn.ExecuteAsync(updateSql, new
                {
                    attendanceId = existingId.Value,
                    isSkipped = isSkipped ? 1 : 0,
                    quantity,
                    status,
                    notes
                });
            }
            else
            {
                string insertSql = @"
                    INSERT INTO Attendance (subscription_id, attendance_date, status, is_skipped, quantity, notes, marked_by, marked_at)
                    VALUES (@subscriptionId, @date, @status, @isSkipped, @quantity, @notes, 'RESIDENT', NOW());
                ";
                return await conn.ExecuteAsync(insertSql, new
                {
                    subscriptionId,
                    date = date.Date,
                    status,
                    isSkipped = isSkipped ? 1 : 0,
                    quantity,
                    notes
                });
            }
        }

        public async Task<int> RequestAdjustment(int subscriptionId, DateTime date, bool isSkipped, decimal? quantity, string? notes)
        {
            if (date.Date < DateTime.Today)
                throw new InvalidOperationException("Past dates cannot be changed.");

            using IDbConnection conn = _db.CreateConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();

            var subInfo = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT status, schedule, start_date, resident_id, provider_id FROM Subscription WHERE subscription_id = @subscriptionId LIMIT 1 FOR UPDATE;",
                new { subscriptionId }, tx);

            if (subInfo == null)
                throw new InvalidOperationException("Subscription not found.");
            if (!string.Equals((string)(subInfo.status ?? ""), "ACTIVE", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Only active subscriptions can be changed.");
            if (!IsScheduledForDate((string)(subInfo.schedule ?? ""), date))
                throw new InvalidOperationException("Service is not scheduled for this date according to the subscription schedule.");
            if (subInfo.start_date != null && Convert.ToDateTime(subInfo.start_date).Date > date.Date)
                throw new InvalidOperationException("Cannot adjust dates before the subscription start date.");

            var existing = await conn.QueryFirstOrDefaultAsync<AttendanceRequestRow>(@"
                SELECT attendance_id AS AttendanceId,
                       status AS Status,
                       visit_status AS VisitStatus,
                       quantity AS Quantity,
                       is_skipped AS IsSkipped,
                       notes AS Notes,
                       requested_quantity AS RequestedQuantity,
                       requested_is_skipped AS RequestedIsSkipped,
                       requested_notes AS RequestedNotes
                FROM Attendance
                WHERE subscription_id = @subscriptionId AND attendance_date = @date
                FOR UPDATE;",
                new { subscriptionId, date = date.Date }, tx);

            if (existing != null)
            {
                string existingStatus = (existing.Status ?? "").ToUpperInvariant();
                string existingVisit = (existing.VisitStatus ?? "").ToUpperInvariant();

                if (existingStatus == "PRESENT" || existingVisit == "COMPLETED" || existingVisit == "ARRIVED")
                    throw new InvalidOperationException("This service has already been received and can no longer be changed.");

                if (existingStatus == "OUT_OF_STATION")
                    throw new InvalidOperationException("This day is marked out of station. Change the out-of-station period first.");
            }

            string sql = @"
                INSERT INTO Attendance
                    (subscription_id, attendance_date, status, visit_status, is_skipped, quantity, notes,
                     requested_quantity, requested_is_skipped, requested_notes, requested_at, marked_by)
                VALUES
                    (@subscriptionId, @date, 'PENDING', 'REQUESTED', 0, 1.0, NULL,
                     @quantity, @isSkipped, @notes, NOW(), 'RESIDENT')
                ON DUPLICATE KEY UPDATE
                    visit_status = 'REQUESTED',
                    requested_quantity = @quantity,
                    requested_is_skipped = @isSkipped,
                    requested_notes = @notes,
                    requested_at = NOW(),
                    marked_by = 'RESIDENT';
            ";

            int rows = await conn.ExecuteAsync(sql, new
            {
                subscriptionId,
                date = date.Date,
                isSkipped = isSkipped ? 1 : 0,
                quantity,
                notes
            }, tx);

            // Send notification to the provider using simple step-by-step lookups
            if (subInfo != null)
            {
                int resId = (int)subInfo.resident_id;
                int provId = (int)subInfo.provider_id;

                string resName = await conn.ExecuteScalarAsync<string>(
                    "SELECT user_name FROM `User` WHERE user_id = @resId LIMIT 1;", new { resId }, tx) ?? "Resident";

                int provUserId = await conn.ExecuteScalarAsync<int>(
                    "SELECT user_id FROM ServiceProvider WHERE provider_id = @provId LIMIT 1;", new { provId }, tx);

                if (provUserId > 0)
                {
                    string reqDesc = isSkipped ? "to pause delivery" : $"{(quantity ?? 1.0m):0.##}L {(notes ?? "")}".Trim();
                    string notifMessage = $"{resName} requested {reqDesc} on {date:MMM dd}";
                    await conn.ExecuteAsync(@"
                        INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                        VALUES (@provUserId, 'Service Adjustment Request', @notifMessage, 'REQUEST', 0, NOW());
                    ", new { provUserId, notifMessage }, tx);
                }
            }

            tx.Commit();
            return rows;
        }

        public async Task<int> RespondAdjustment(int subscriptionId, DateTime date, string action, decimal? counterQuantity = null, string? counterNotes = null)
        {
            string actionUpper = (action ?? "").Trim().ToUpperInvariant();
            if (actionUpper != "ACCEPT" && actionUpper != "COUNTER" && actionUpper != "DECLINE")
                throw new ArgumentException("Action must be ACCEPT, COUNTER, or DECLINE.");

            using IDbConnection conn = _db.CreateConnection();
            conn.Open();
            using var tx = conn.BeginTransaction();

            var subInfo = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT status, schedule, start_date FROM Subscription WHERE subscription_id = @subscriptionId LIMIT 1 FOR UPDATE;",
                new { subscriptionId }, tx);

            if (subInfo == null)
                throw new InvalidOperationException("Subscription not found.");
            if (!string.Equals((string)(subInfo.status ?? ""), "ACTIVE", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Subscription is not active.");
            if (subInfo.start_date != null && Convert.ToDateTime(subInfo.start_date).Date > date.Date)
                throw new InvalidOperationException("Cannot respond to adjustment for a date before subscription start date.");
            if (!IsScheduledForDate((string)(subInfo.schedule ?? ""), date))
                throw new InvalidOperationException("Service is not scheduled for this date.");

            var row = await conn.QueryFirstOrDefaultAsync<AttendanceRequestRow>(@"
                SELECT attendance_id AS AttendanceId,
                       status AS Status,
                       visit_status AS VisitStatus,
                       quantity AS Quantity,
                       is_skipped AS IsSkipped,
                       notes AS Notes,
                       requested_quantity AS RequestedQuantity,
                       requested_is_skipped AS RequestedIsSkipped,
                       requested_notes AS RequestedNotes
                FROM Attendance
                WHERE subscription_id = @subscriptionId AND attendance_date = @date
                FOR UPDATE;",
                new { subscriptionId, date = date.Date }, tx);

            if (row == null)
                throw new InvalidOperationException("No adjustment request found for this date.");

            string currentVisit = (row.VisitStatus ?? "").ToUpperInvariant();
            if (currentVisit != "REQUESTED" && currentVisit != "COUNTER_OFFER")
                throw new InvalidOperationException("There is no pending adjustment request for this date.");

            int rows;
            string notifyMsg;

            if (actionUpper == "COUNTER")
            {
                decimal quantity = counterQuantity ?? row.RequestedQuantity ?? row.Quantity ?? 1.0m;
                string? notes = counterNotes ?? row.RequestedNotes;

                rows = await conn.ExecuteAsync(@"
                    UPDATE Attendance
                    SET visit_status = 'COUNTER_OFFER',
                        requested_quantity = @quantity,
                        requested_notes = @notes,
                        requested_at = NOW(),
                        marked_by = 'PROVIDER',
                        marked_at = NOW()
                    WHERE subscription_id = @subscriptionId AND attendance_date = @date;",
                    new { subscriptionId, date = date.Date, quantity, notes }, tx);

                notifyMsg = $"Provider proposed a counter-offer: {quantity:0.##}L ({notes ?? "Limited stock"}).";
            }
            else if (actionUpper == "DECLINE")
            {
                rows = await conn.ExecuteAsync(@"
                    UPDATE Attendance
                    SET visit_status = 'DECLINED',
                        marked_by = 'PROVIDER',
                        marked_at = NOW()
                    WHERE subscription_id = @subscriptionId AND attendance_date = @date;",
                    new { subscriptionId, date = date.Date }, tx);

                notifyMsg = $"Provider declined the modification request. ({counterNotes ?? "Unavailable"}).";
            }
            else
            {
                bool skip = (row.RequestedIsSkipped ?? row.IsSkipped ?? 0) == 1;
                decimal quantity = row.RequestedQuantity ?? row.Quantity ?? 1.0m;
                string? notes = row.RequestedNotes ?? row.Notes;
                string newStatus = skip ? "ABSENT" : "PENDING";

                rows = await conn.ExecuteAsync(@"
                    UPDATE Attendance
                    SET quantity = @quantity,
                        is_skipped = @isSkipped,
                        notes = @notes,
                        status = @newStatus,
                        visit_status = 'APPROVED',
                        requested_quantity = NULL,
                        requested_is_skipped = NULL,
                        requested_notes = NULL,
                        requested_at = NULL,
                        marked_by = 'PROVIDER',
                        marked_at = NOW()
                    WHERE subscription_id = @subscriptionId AND attendance_date = @date;",
                    new
                    {
                        subscriptionId,
                        date = date.Date,
                        quantity,
                        isSkipped = skip ? 1 : 0,
                        notes,
                        newStatus
                    }, tx);

                notifyMsg = skip
                    ? "Your provider accepted your request to pause delivery."
                    : $"Your provider accepted your request for {quantity:0.##}L.";
            }

            // Send notification to resident using simple step-by-step lookup
            int residentId = await conn.ExecuteScalarAsync<int>(
                "SELECT resident_id FROM Subscription WHERE subscription_id = @subscriptionId LIMIT 1;",
                new { subscriptionId }, tx);

            if (residentId > 0)
            {
                await conn.ExecuteAsync(@"
                    INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                    VALUES (@residentId, 'Service Request Update', @notifyMsg, 'REQUEST', 0, NOW());
                ", new { residentId, notifyMsg }, tx);
            }

            tx.Commit();
            return rows;
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Resident attaches specific delivery instructions for a date
        // ========================================================================
        public async Task<int> SaveInstructions(int subscriptionId, DateTime date, string instructions)
        {
            using IDbConnection conn = _db.CreateConnection();
            string sql = @"
                INSERT INTO Attendance (subscription_id, attendance_date, status, visit_status, instructions)
                VALUES (@subscriptionId, @date, 'PENDING', 'SCHEDULED', @instructions)
                ON DUPLICATE KEY UPDATE instructions = @instructions;
            ";
            return await conn.ExecuteAsync(sql, new { subscriptionId, date = date.Date, instructions });
        }
    }
}
