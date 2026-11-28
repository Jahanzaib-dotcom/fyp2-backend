using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    public partial class AttendanceRepository
    {
        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets monthly calendar attendance records for a subscription.
        // 📥 INPUTS / PARAMETERS:
        //    - subscriptionId: The subscription to check.
        //    - year (optional): e.g. 2026.
        //    - month (optional): e.g. 2 (for February).
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of daily attendance records for the calendar view.
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetBySubscription(int subscriptionId, int? year = null, int? month = null)
        {
            await ProcessAttendanceTimeouts(subscriptionId);
            using IDbConnection conn = _db.CreateConnection();

            string sql = @"
                SELECT attendance_id AS AttendanceId, 
                       subscription_id AS SubscriptionId,
                       attendance_date AS AttendanceDate, 
                       status AS Status,
                       visit_status AS VisitStatus, 
                       is_skipped AS IsSkipped,
                       quantity AS Quantity, 
                       notes AS Notes, 
                       instructions AS Instructions,
                       marked_by AS MarkedBy,
                       updated_at AS UpdatedAt
                FROM Attendance
                WHERE subscription_id = @subscriptionId
                  AND (@year IS NULL OR YEAR(attendance_date) = @year)
                  AND (@month IS NULL OR MONTH(attendance_date) = @month)
                ORDER BY attendance_date ASC;
            ";

            return await conn.QueryAsync(sql, new { subscriptionId, year, month });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets today's delivery jobs for a provider's route.
        // 📥 INPUTS / PARAMETERS:
        //    - providerId: The service provider's ID.
        //    - date (optional): Defaults to today's date.
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of households to deliver to today with current visit status.
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetTodayJobsForProvider(int providerId, DateTime? date = null)
        {
            if (date == null || date.Value.Date == DateTime.Today)
            {
                await ProcessAttendanceTimeouts();
            }
            using IDbConnection conn = _db.CreateConnection();
            DateTime today = date?.Date ?? DateTime.Today;

            // Step 1: Get active subscriptions for this provider scheduled for today (respecting start date)
            var subs = (await conn.QueryAsync<dynamic>(
                "SELECT * FROM Subscription WHERE provider_id = @providerId AND status = 'ACTIVE' AND (start_date IS NULL OR start_date <= @today) ORDER BY visit_time ASC;",
                new { providerId, today })).Where(s => IsScheduledForDate((string)(s.schedule ?? ""), today)).ToList();

            int currentProvUserId = await conn.ExecuteScalarAsync<int>(
                "SELECT user_id FROM ServiceProvider WHERE provider_id = @providerId LIMIT 1;",
                new { providerId });
            if (currentProvUserId == 0) currentProvUserId = providerId;

            // Check if this provider is currently out of station (on leave) today
            bool isSelfOos = await conn.ExecuteScalarAsync<int>(@"
                SELECT COUNT(1) FROM OutOfStation oos
                JOIN ServiceProvider sp ON oos.user_id = sp.user_id
                WHERE (sp.provider_id = @providerId OR oos.user_id = @providerId OR oos.user_id = @currentProvUserId)
                  AND oos.status = 'ACTIVE'
                  AND @today BETWEEN oos.start_date AND oos.end_date;
            ", new { providerId, currentProvUserId, today }) > 0;

            if (isSelfOos)
            {
                subs.Clear(); // Primary provider is on leave; regular jobs are covered by alternate or paused
            }

            // Get delegated jobs from other providers who are out of station
            var delegatedSubs = (await conn.QueryAsync<dynamic>(@"
                SELECT s.*, u.user_name AS CoveringForName
                FROM Subscription s
                JOIN ServiceProvider sp ON s.provider_id = sp.provider_id
                JOIN OutOfStation oos ON oos.user_id = sp.user_id
                JOIN `User` u ON sp.user_id = u.user_name
                WHERE oos.user_role = 'PROVIDER'
                  AND oos.action = 'ALTERNATE'
                  AND oos.status = 'ACTIVE'
                  AND @today BETWEEN oos.start_date AND oos.end_date
                  AND (oos.alternate_user_id = @currentProvUserId 
                       OR oos.alternate_user_id = @providerId
                       OR oos.alternate_user_id IN (SELECT user_id FROM ServiceProvider WHERE provider_id = @providerId))
                  AND s.status = 'ACTIVE'
                  AND (s.start_date IS NULL OR s.start_date <= @today)
                ORDER BY s.visit_time ASC;
            ", new { today, currentProvUserId, providerId })).ToList();

            subs.AddRange(delegatedSubs.Where(s => IsScheduledForDate((string)(s.schedule ?? ""), today)));

            var result = new List<dynamic>();

            // Step 2: In a loop, look up resident name and attendance status
            foreach (var sub in subs)
            {
                int subId = (int)sub.subscription_id;
                int resId = (int)sub.resident_id;
                int srvId = (int)sub.service_id;
                string? coveringFor = null;
                try { coveringFor = (string?)sub.CoveringForName; } catch {}

                var resident = await conn.QueryFirstOrDefaultAsync<dynamic>(
                    "SELECT user_name, contact_no FROM `User` WHERE user_id = @resId;", new { resId });

                string serviceName = await conn.ExecuteScalarAsync<string>(
                    "SELECT service FROM Service WHERE service_id = @srvId;", new { srvId }) ?? "Service";

                var att = await conn.QueryFirstOrDefaultAsync<dynamic>(
                    "SELECT * FROM Attendance WHERE subscription_id = @subId AND attendance_date = @today;",
                    new { subId, today });

                int attSkipped = 0;
                decimal attQty = 1.0m;
                int reqSkipped = 0;
                decimal? reqQty = null;
                if (att != null)
                {
                    try { if (att.is_skipped != null) attSkipped = Convert.ToInt32(att.is_skipped); } catch {}
                    try { if (att.quantity != null) attQty = Convert.ToDecimal(att.quantity); } catch {}
                    try { if (att.requested_is_skipped != null) reqSkipped = Convert.ToInt32(att.requested_is_skipped); } catch {}
                    try { if (att.requested_quantity != null) reqQty = Convert.ToDecimal(att.requested_quantity); } catch {}
                }

                result.Add(new
                {
                    SubscriptionId = subId,
                    ResidentId = resId,
                    ResidentName = resident != null ? (string)resident.user_name : "Resident",
                    ResidentContact = resident != null ? (string)resident.contact_no : "",
                    ServiceName = serviceName,
                    ProductDetails = (string)(sub.product_details ?? "Daily Service"),
                    VisitTime = (string)(sub.visit_time?.ToString() ?? "07:00 AM"),
                    VisitEndTime = (string)(sub.visit_end_time?.ToString() ?? "08:00 AM"),
                    AttendanceId = att != null ? (int?)att.attendance_id : null,
                    HasRecord = att != null ? 1 : 0,
                    VisitStatus = att != null ? (string)att.visit_status : "UPCOMING",
                    AttendanceStatus = att != null ? (string)att.status : "PENDING",
                    IsSkipped = attSkipped,
                    Quantity = attQty,
                    RequestedQuantity = reqQty,
                    RequestedIsSkipped = reqSkipped,
                    RequestedNotes = att != null ? (string?)att.requested_notes : null,
                    Notes = att != null ? (string?)att.notes : null,
                    Instructions = att != null ? (string?)att.instructions : null,
                    MarkedBy = att != null ? (string?)att.marked_by : null,
                    AttendanceDate = today,
                    IsProviderDelegated = coveringFor != null ? 1 : 0,
                    DelegatedFromProviderName = coveringFor
                });
            }

            return result;
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets daily service schedule or history for a resident.
        // 📥 INPUTS / PARAMETERS:
        //    - residentId: The resident's User ID.
        //    - date (optional): Defaults to today's date.
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of services taken or to be taken on this date with status and quantity.
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetJobsForResident(int residentId, DateTime? date = null)
        {
            if (date == null || date.Value.Date == DateTime.Today)
            {
                await ProcessAttendanceTimeouts();
            }
            using IDbConnection conn = _db.CreateConnection();
            DateTime targetDate = date?.Date ?? DateTime.Today;
            var result = new List<dynamic>();

            // Step 1: Get active subscriptions for this resident scheduled for target date (respecting start date)
            var subs = (await conn.QueryAsync<dynamic>(
                "SELECT * FROM Subscription WHERE resident_id = @residentId AND status = 'ACTIVE' AND start_date <= @targetDate ORDER BY visit_time ASC;",
                new { residentId, targetDate })).Where(s => IsScheduledForDate((string)(s.schedule ?? ""), targetDate)).ToList();

            // Step 2: Loop to look up provider name, email, contact, image, and attendance
            foreach (var sub in subs)
            {
                int subId = (int)sub.subscription_id;
                int provId = (int)sub.provider_id;
                int srvId = (int)sub.service_id;

                var provUser = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
                    SELECT u.user_name, u.user_email, u.contact_no, u.user_image
                    FROM ServiceProvider sp
                    JOIN `User` u ON sp.user_id = u.user_id
                    WHERE sp.provider_id = @provId;
                ", new { provId });

                // Check if provider is on leave with an alternate covering
                var provOos = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
                    SELECT oos.action AS OosAction, alt.name AS AlternateName, alt.phone AS AlternatePhone
                    FROM OutOfStation oos
                    LEFT JOIN Alternate alt ON oos.alternate_id = alt.alternate_id
                    WHERE oos.user_id IN (SELECT user_id FROM ServiceProvider WHERE provider_id = @provId)
                      AND oos.status = 'ACTIVE'
                      AND @targetDate BETWEEN oos.start_date AND oos.end_date
                    LIMIT 1;
                ", new { provId, targetDate });

                string? provOosAction = null;
                string? provAltName = null;
                if (provOos != null)
                {
                    try { provOosAction = (string?)provOos.OosAction; } catch {}
                    try { provAltName = (string?)provOos.AlternateName; } catch {}
                }

                string providerDisplayName = provUser != null ? (string)provUser.user_name : "Provider";
                if (provOosAction == "ALTERNATE" && !string.IsNullOrEmpty(provAltName))
                {
                    string baseName = provUser != null ? (string)provUser.user_name : "Provider";
                    providerDisplayName = $"{provAltName} (Covering for {baseName})";
                }

                string serviceName = await conn.ExecuteScalarAsync<string>(
                    "SELECT service FROM Service WHERE service_id = @srvId;", new { srvId }) ?? "Service";

                var att = await conn.QueryFirstOrDefaultAsync<dynamic>(
                    "SELECT * FROM Attendance WHERE subscription_id = @subId AND attendance_date = @targetDate;",
                    new { subId, targetDate });

                int attSkipped = 0;
                decimal attQty = 1.0m;
                int reqSkipped = 0;
                decimal? reqQty = null;
                if (att != null)
                {
                    try { if (att.is_skipped != null) attSkipped = Convert.ToInt32(att.is_skipped); } catch {}
                    try { if (att.quantity != null) attQty = Convert.ToDecimal(att.quantity); } catch {}
                    try { if (att.requested_is_skipped != null) reqSkipped = Convert.ToInt32(att.requested_is_skipped); } catch {}
                    try { if (att.requested_quantity != null) reqQty = Convert.ToDecimal(att.requested_quantity); } catch {}
                }

                result.Add(new
                {
                    SubscriptionId = subId,
                    ProviderId = provId,
                    ServiceId = srvId,
                    ServiceName = serviceName,
                    ProviderName = providerDisplayName,
                    ProviderEmail = provUser != null ? (string)provUser.user_email : "",
                    ProviderContact = provUser != null ? (string)provUser.contact_no : "",
                    ProviderImage = provUser != null ? (string)provUser.user_image : null,
                    ProductDetails = (string)(sub.product_details ?? "Daily Service"),
                    VisitTime = (string)(sub.visit_time?.ToString() ?? "07:00 AM"),
                    VisitEndTime = (string)(sub.visit_end_time?.ToString() ?? "08:00 AM"),
                    DailyRate = (decimal)sub.daily_rate,
                    AttendanceId = att != null ? (int?)att.attendance_id : null,
                    HasRecord = att != null ? 1 : 0,
                    VisitStatus = att != null ? (string)att.visit_status : "UPCOMING",
                    AttendanceStatus = att != null ? (string)att.status : "PENDING",
                    IsSkipped = attSkipped,
                    Quantity = attQty,
                    RequestedQuantity = reqQty,
                    RequestedIsSkipped = reqSkipped,
                    RequestedNotes = att != null ? (string?)att.requested_notes : null,
                    Notes = att != null ? (string?)att.notes : null,
                    Instructions = att != null ? (string?)att.instructions : null,
                    MarkedBy = att != null ? (string?)att.marked_by : null,
                    AttendanceDate = targetDate,
                    IsDelegated = 0,
                    DelegatedFromResidentName = (string?)null,
                    IsProviderDelegated = provOosAction == "ALTERNATE" ? 1 : 0,
                    DelegatedFromProviderName = provOosAction == "ALTERNATE" ? (provUser != null ? (string?)provUser.user_name : null) : null
                });
            }

            // Step 3: Check for delegated neighbor deliveries
            var activeDelegations = (await conn.QueryAsync<dynamic>(@"
                SELECT oos.user_id AS OriginalResidentUserId, u.user_name AS OriginalResidentName
                FROM OutOfStation oos
                JOIN `User` u ON oos.user_id = u.user_id
                WHERE oos.action = 'ALTERNATE' 
                  AND oos.status = 'ACTIVE' 
                  AND @targetDate BETWEEN oos.start_date AND oos.end_date
                  AND oos.alternate_user_id = @residentId;
            ", new { residentId, targetDate })).ToList();

            foreach (var del in activeDelegations)
            {
                int origUserId = (int)del.OriginalResidentUserId;
                string origName = (string)del.OriginalResidentName;

                var neighborSubs = (await conn.QueryAsync<dynamic>(
                    "SELECT * FROM Subscription WHERE resident_id = @origUserId AND status = 'ACTIVE';",
                    new { origUserId })).Where(s => IsScheduledForDate((string)(s.schedule ?? ""), targetDate)).ToList();

                foreach (var nSub in neighborSubs)
                {
                    int nSubId = (int)nSub.subscription_id;
                    int nProvId = (int)nSub.provider_id;
                    int nSrvId = (int)nSub.service_id;

                    var provUser = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
                        SELECT u.user_name, u.user_email, u.contact_no, u.user_image
                        FROM ServiceProvider sp JOIN `User` u ON sp.user_id = u.user_id WHERE sp.provider_id = @nProvId;
                    ", new { nProvId });

                    string serviceName = await conn.ExecuteScalarAsync<string>(
                        "SELECT service FROM Service WHERE service_id = @nSrvId;", new { nSrvId }) ?? "Service";

                    var att = await conn.QueryFirstOrDefaultAsync<dynamic>(
                        "SELECT * FROM Attendance WHERE subscription_id = @nSubId AND attendance_date = @targetDate;",
                        new { nSubId, targetDate });

                    int attSkipped = 0;
                    decimal attQty = 1.0m;
                    int reqSkipped = 0;
                    decimal? reqQty = null;
                    if (att != null)
                    {
                        try { if (att.is_skipped != null) attSkipped = Convert.ToInt32(att.is_skipped); } catch {}
                        try { if (att.quantity != null) attQty = Convert.ToDecimal(att.quantity); } catch {}
                        try { if (att.requested_is_skipped != null) reqSkipped = Convert.ToInt32(att.requested_is_skipped); } catch {}
                        try { if (att.requested_quantity != null) reqQty = Convert.ToDecimal(att.requested_quantity); } catch {}
                    }

                    result.Add(new
                    {
                        SubscriptionId = nSubId,
                        ProviderId = nProvId,
                        ServiceId = nSrvId,
                        ServiceName = serviceName,
                        ProviderName = provUser != null ? (string)provUser.user_name : "Provider",
                        ProviderEmail = provUser != null ? (string)provUser.user_email : "",
                        ProviderContact = provUser != null ? (string)provUser.contact_no : "",
                        ProviderImage = provUser != null ? (string)provUser.user_image : null,
                        ProductDetails = (string)(nSub.product_details ?? "Daily Service"),
                        VisitTime = (string)(nSub.visit_time?.ToString() ?? "07:00 AM"),
                        VisitEndTime = (string)(nSub.visit_end_time?.ToString() ?? "08:00 AM"),
                        DailyRate = (decimal)nSub.daily_rate,
                        AttendanceId = att != null ? (int?)att.attendance_id : null,
                        HasRecord = att != null ? 1 : 0,
                        VisitStatus = att != null ? (string)att.visit_status : "UPCOMING",
                        AttendanceStatus = att != null ? (string)att.status : "PENDING",
                        IsSkipped = attSkipped,
                        Quantity = attQty,
                        RequestedQuantity = reqQty,
                        RequestedIsSkipped = reqSkipped,
                        RequestedNotes = att != null ? (string?)att.requested_notes : null,
                        Notes = att != null ? (string?)att.notes : null,
                        Instructions = att != null ? (string?)att.instructions : null,
                        MarkedBy = att != null ? (string?)att.marked_by : null,
                        AttendanceDate = targetDate,
                        IsDelegated = 1,
                        DelegatedFromResidentName = origName
                    });
                }
            }

            return result;
        }
    }
}
