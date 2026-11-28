using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    // ============================================================================
    // 📋 SUBSCRIPTION REPOSITORY (Beginner-Level Step-by-Step Version)
    //
    // Manages active household service delivery agreements.
    // Modularized with small single-purpose helper functions for easy reading.
    // ============================================================================
    public class SubscriptionRepository
    {
        private readonly SqlConnectionFactory _db;
        private readonly AttendanceRepository _attRepo;

        public SubscriptionRepository(SqlConnectionFactory db, AttendanceRepository attRepo)
        {
            _db = db;
            _attRepo = attRepo;
        }

        // ========================================================================
        // 📌 FUNCTION 1: Get 1 subscription by ID
        // ========================================================================
        public async Task<dynamic?> GetById(int id)
        {
            using IDbConnection conn = _db.CreateConnection();

            // 1. Get the base subscription
            var sub = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT * FROM Subscription WHERE subscription_id = @id;", new { id });

            if (sub == null) return null;

            // 2. Look up resident name and contact
            var resident = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT user_name, contact_no FROM `User` WHERE user_id = @userId;", 
                new { userId = (int)sub.resident_id });

            // 3. Look up service name
            string serviceName = await conn.ExecuteScalarAsync<string>(
                "SELECT service FROM Service WHERE service_id = @serviceId;", 
                new { serviceId = (int)sub.service_id }) ?? "Service";

            // 4. Look up provider user id
            int? providerUserId = await conn.ExecuteScalarAsync<int?>(
                "SELECT user_id FROM ServiceProvider WHERE provider_id = @providerId;", 
                new { providerId = (int)sub.provider_id });

            // 5. Return clean object
            return new
            {
                SubscriptionId = (int)sub.subscription_id,
                RequestId = (int?)sub.request_id,
                ResidentId = (int)sub.resident_id,
                ResidentName = resident != null ? (string)resident.user_name : "Resident",
                ResidentContact = resident != null ? (string)resident.contact_no : "",
                ProviderId = (int)sub.provider_id,
                ProviderUserId = providerUserId,
                ServiceId = (int)sub.service_id,
                ServiceName = serviceName,
                ProductDetails = (string)(sub.product_details ?? "Daily Service"),
                Schedule = (string)(sub.schedule ?? "Daily"),
                VisitTime = (string)(sub.visit_time?.ToString() ?? "07:00 AM"),
                VisitEndTime = (string)(sub.visit_end_time?.ToString() ?? "08:00 AM"),
                DailyRate = (decimal)sub.daily_rate,
                StartDate = sub.start_date != null ? Convert.ToDateTime(sub.start_date).ToString("yyyy-MM-dd") : null,
                Status = (string)sub.status,
                CreatedAt = sub.created_at
            };
        }

        // ========================================================================
        // 📌 FUNCTION 2: Get all subscriptions for a resident
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetByResident(int residentId)
        {
            await _attRepo.ProcessAttendanceTimeouts();
            using IDbConnection conn = _db.CreateConnection();
            var resultList = new List<dynamic>();

            // Step 1: Query resident's own active subscriptions
            string getSubsSql = "SELECT * FROM Subscription WHERE resident_id = @residentId AND UPPER(status) != 'CANCELLED' ORDER BY subscription_id DESC;";
            var ownSubs = (await conn.QueryAsync<dynamic>(getSubsSql, new { residentId })).ToList();

            foreach (var sub in ownSubs)
            {
                var card = await MapResidentSubscriptionCardAsync(conn, sub, isDelegated: false);
                resultList.Add(card);
            }

            // Step 2: Query active neighbor delegations to this resident
            string getDelegatedOosSql = @"
                SELECT oos.user_id AS OriginalResidentUserId, 
                       u.user_name AS OriginalResidentName, 
                       u.contact_no AS OriginalResidentPhone
                FROM OutOfStation oos
                JOIN `User` u ON oos.user_id = u.user_id
                WHERE oos.action = 'ALTERNATE' 
                  AND oos.status = 'ACTIVE' 
                  AND CURRENT_DATE() BETWEEN oos.start_date AND oos.end_date
                  AND oos.alternate_user_id = @residentId;
            ";
            var activeDelegations = (await conn.QueryAsync<dynamic>(getDelegatedOosSql, new { residentId })).ToList();

            foreach (var del in activeDelegations)
            {
                int origUserId = (int)del.OriginalResidentUserId;
                string origName = (string)del.OriginalResidentName;
                string origPhone = (string)del.OriginalResidentPhone;

                var neighborSubs = await conn.QueryAsync<dynamic>(
                    "SELECT * FROM Subscription WHERE resident_id = @origUserId AND UPPER(status) != 'CANCELLED';",
                    new { origUserId });

                foreach (var nSub in neighborSubs)
                {
                    var card = await MapResidentSubscriptionCardAsync(
                        conn, nSub, isDelegated: true, currentResidentId: residentId, origName: origName, origPhone: origPhone);
                    resultList.Add(card);
                }
            }

            return resultList;
        }

        // ========================================================================
        // 📌 FUNCTION 3: Get all client subscriptions for a visitor / provider
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetByProvider(int providerId)
        {
            await _attRepo.ProcessAttendanceTimeouts();
            using IDbConnection conn = _db.CreateConnection();
            var resultList = new List<dynamic>();

            // Step 1: Query direct subscriptions for this provider
            string getSubsSql = @"
                SELECT s.* 
                FROM Subscription s
                LEFT JOIN ServiceProvider sp ON s.provider_id = sp.provider_id
                WHERE (s.provider_id = @providerId OR sp.user_id = @providerId)
                  AND UPPER(s.status) = 'ACTIVE'
                  AND (s.start_date IS NULL OR s.start_date <= CURRENT_DATE())
                ORDER BY s.subscription_id DESC;
            ";
            var subs = (await conn.QueryAsync<dynamic>(getSubsSql, new { providerId })).ToList();

            foreach (var sub in subs)
            {
                var card = await MapProviderClientCardAsync(conn, sub, isProviderDelegated: false);
                resultList.Add(card);
            }

            // Step 2: Query colleague provider delegations
            int currentProvUserId = await conn.ExecuteScalarAsync<int>(
                "SELECT user_id FROM ServiceProvider WHERE provider_id = @providerId LIMIT 1;",
                new { providerId });
            if (currentProvUserId == 0) currentProvUserId = providerId;

            string getDelegatedProvSql = @"
                SELECT oos.user_id AS OriginalProviderUserId, 
                       u.user_name AS OriginalProviderName, 
                       u.contact_no AS OriginalProviderPhone,
                       sp.provider_id AS OriginalProviderId
                FROM OutOfStation oos
                JOIN `User` u ON oos.user_id = u.user_id
                LEFT JOIN ServiceProvider sp ON sp.user_id = oos.user_id
                WHERE oos.action = 'ALTERNATE' 
                  AND oos.status = 'ACTIVE' 
                  AND CURRENT_DATE() BETWEEN oos.start_date AND oos.end_date
                  AND oos.alternate_user_id = @currentProvUserId;
            ";
            var activeProvDelegations = (await conn.QueryAsync<dynamic>(getDelegatedProvSql, new { currentProvUserId })).ToList();

            foreach (var pDel in activeProvDelegations)
            {
                string origName = (string)pDel.OriginalProviderName;
                int? origProvId = (int?)pDel.OriginalProviderId;
                if (!origProvId.HasValue) continue;

                var colleagueSubs = await conn.QueryAsync<dynamic>(@"
                    SELECT * FROM Subscription 
                    WHERE provider_id = @origProvId 
                      AND UPPER(status) = 'ACTIVE' 
                      AND (start_date IS NULL OR start_date <= CURRENT_DATE());
                ", new { origProvId = origProvId.Value });

                foreach (var cSub in colleagueSubs)
                {
                    var card = await MapProviderClientCardAsync(conn, cSub, isProviderDelegated: true, delegatedFromProviderName: origName);
                    resultList.Add(card);
                }
            }

            return resultList;
        }

        // ========================================================================
        // 📌 FUNCTION 4: Create a new subscription
        // ========================================================================
        public async Task<int> Create(int? requestId, int residentId, int providerId, int serviceId, string productDetails, string schedule, string visitTime, string visitEndTime, decimal dailyRate)
        {
            using IDbConnection conn = _db.CreateConnection();

            string sql = @"
                INSERT INTO Subscription 
                    (request_id, resident_id, provider_id, service_id, start_date, product_details, schedule, visit_time, visit_end_time, daily_rate, status)
                VALUES 
                    (@requestId, @residentId, @providerId, @serviceId, CURDATE(), @productDetails, @schedule, @visitTime, @visitEndTime, @dailyRate, 'ACTIVE');
                SELECT LAST_INSERT_ID();
            ";

            int subId = await conn.ExecuteScalarAsync<int>(sql, new { requestId, residentId, providerId, serviceId, productDetails, schedule, visitTime, visitEndTime, dailyRate });

            if (requestId.HasValue)
            {
                await conn.ExecuteAsync("UPDATE ServiceRequest SET status = 'ACCEPTED' WHERE request_id = @requestId;", new { requestId });
            }

            return subId;
        }

        // ========================================================================
        // 📌 FUNCTION 5: Pause or resume subscription
        // ========================================================================
        public async Task<int> UpdateStatus(int subscriptionId, string status)
        {
            using IDbConnection conn = _db.CreateConnection();
            string sql = "UPDATE Subscription SET status = @status WHERE subscription_id = @subscriptionId;";
            return await conn.ExecuteAsync(sql, new { subscriptionId, status });
        }

        // ========================================================================
        // 📌 FUNCTION 6: Change daily plan directly
        // ========================================================================
        public async Task<int> UpdatePlan(int subscriptionId, decimal dailyRate, string productDetails, string? schedule = null, string? visitTime = null, string? visitEndTime = null)
        {
            using IDbConnection conn = _db.CreateConnection();
            string sql = @"
                UPDATE Subscription 
                SET daily_rate = @dailyRate,
                    product_details = @productDetails,
                    schedule = COALESCE(@schedule, schedule),
                    visit_time = COALESCE(@visitTime, visit_time),
                    visit_end_time = COALESCE(@visitEndTime, visit_end_time)
                WHERE subscription_id = @subscriptionId;
            ";
            return await conn.ExecuteAsync(sql, new { subscriptionId, dailyRate, productDetails, schedule, visitTime, visitEndTime });
        }

        // ========================================================================
        // 📌 FUNCTION 7: Resident requests a permanent plan change
        // ========================================================================
        public async Task<int> RequestPlanChange(int subscriptionId, decimal dailyRate, string productDetails)
        {
            using IDbConnection conn = _db.CreateConnection();
            string sql = @"
                UPDATE Subscription 
                SET pending_daily_rate = @dailyRate,
                    pending_product_details = @productDetails,
                    plan_change_status = 'REQUESTED',
                    plan_change_notes = NULL,
                    plan_change_requested_at = NOW()
                WHERE subscription_id = @subscriptionId;
            ";
            return await conn.ExecuteAsync(sql, new { subscriptionId, dailyRate, productDetails });
        }

        // ========================================================================
        // 📌 FUNCTION 8: Provider or Resident responds to plan change request
        // ========================================================================
        public async Task<int> RespondToPlanChange(int subscriptionId, string action, decimal? counterDailyRate = null, string? counterProductDetails = null, string? notes = null)
        {
            using IDbConnection conn = _db.CreateConnection();
            string actionUpper = action.ToUpperInvariant();

            return actionUpper switch
            {
                "APPROVE" or "ACCEPT" => await ApprovePlanChangeAsync(conn, subscriptionId, notes),
                "COUNTER" => await CounterPlanChangeAsync(conn, subscriptionId, counterDailyRate, counterProductDetails, notes),
                "DECLINE" => await DeclinePlanChangeAsync(conn, subscriptionId, notes),
                _ => 0
            };
        }

        // ========================================================================
        // 📌 FUNCTION 9: Cancel subscription
        // ========================================================================
        public async Task<int> CancelSubscription(int subscriptionId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string sql = "UPDATE Subscription SET status = 'CANCELLED' WHERE subscription_id = @subscriptionId;";
            return await conn.ExecuteAsync(sql, new { subscriptionId });
        }

        // ========================================================================
        // 🛠️ PRIVATE HELPER METHODS - SUBSCRIPTION MAPPING & PLAN RESPONSES
        // ========================================================================

        private static async Task<dynamic> MapResidentSubscriptionCardAsync(
            IDbConnection conn,
            dynamic sub,
            bool isDelegated,
            int? currentResidentId = null,
            string? origName = null,
            string? origPhone = null)
        {
            int subId = (int)sub.subscription_id;
            int provId = (int)sub.provider_id;
            int srvId = (int)sub.service_id;

            var provUser = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
                SELECT u.user_id AS ProviderUserId, 
                       u.user_name AS ProviderName, 
                       u.user_image AS ProviderImage, 
                       COALESCE(sp.rating, 4.8) AS ProviderRating
                FROM ServiceProvider sp
                JOIN `User` u ON sp.user_id = u.user_id
                WHERE sp.provider_id = @provId;
            ", new { provId });

            string serviceName = await conn.ExecuteScalarAsync<string>(
                "SELECT service FROM Service WHERE service_id = @srvId;", new { srvId }) ?? "Service";

            var todayAtt = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT visit_status, status, instructions FROM Attendance WHERE subscription_id = @subId AND attendance_date = CURRENT_DATE();",
                new { subId });

            decimal provRating = 4.8m;
            int pUserId = 0;
            if (provUser != null)
            {
                if (provUser.ProviderRating != null) provRating = (decimal)provUser.ProviderRating;
                if (provUser.ProviderUserId != null) pUserId = (int)provUser.ProviderUserId;
            }

            dynamic? provOos = null;
            if (!isDelegated && pUserId > 0)
            {
                provOos = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
                    SELECT oos.action AS OosAction, alt.name AS AlternateName, alt.phone AS AlternatePhone
                    FROM OutOfStation oos
                    LEFT JOIN Alternate alt ON oos.alternate_id = alt.alternate_id
                    WHERE oos.user_id = @pUserId AND oos.status = 'ACTIVE'
                    LIMIT 1;
                ", new { pUserId });
            }

            return new
            {
                SubscriptionId = subId,
                RequestId = (int?)sub.request_id,
                ResidentId = (int)sub.resident_id,
                ProviderId = provId,
                ProviderUserId = provUser != null ? (int?)provUser.ProviderUserId : null,
                ProviderName = provUser != null ? (string)provUser.ProviderName : "Provider",
                ProviderImage = provUser != null ? (string)provUser.ProviderImage : null,
                ServiceId = srvId,
                ServiceName = serviceName,
                ProductDetails = (string)(sub.product_details ?? "Daily Service"),
                Schedule = (string)(sub.schedule ?? "Daily"),
                VisitTime = (string)(sub.visit_time?.ToString() ?? "07:00 AM"),
                VisitEndTime = (string)(sub.visit_end_time?.ToString() ?? "08:00 AM"),
                DailyRate = (decimal)sub.daily_rate,
                StartDate = sub.start_date != null ? Convert.ToDateTime(sub.start_date).ToString("yyyy-MM-dd") : null,
                Status = (string)sub.status,
                CreatedAt = sub.created_at,
                PendingProductDetails = (string?)sub.pending_product_details,
                PendingDailyRate = (decimal?)sub.pending_daily_rate,
                PlanChangeStatus = (string)(sub.plan_change_status ?? "NONE"),
                PlanChangeNotes = (string?)sub.plan_change_notes,
                PlanChangeRequestedAt = sub.plan_change_requested_at,
                LastPaymentDate = sub.last_payment_date,
                PaymentRequestStatus = (string)(sub.payment_request_status ?? "NONE"),
                PaymentRequestedAmount = (decimal)(sub.payment_requested_amount ?? 0.00m),
                PaymentRequestedAt = sub.payment_requested_at,
                ProviderRating = provRating,
                ProviderIsOutOfStation = provOos != null ? 1 : 0,
                ProviderOosAction = provOos != null ? (string?)provOos.OosAction : null,
                ProviderAlternateName = provOos != null ? (string?)provOos.AlternateName : null,
                ProviderAlternatePhone = provOos != null ? (string?)provOos.AlternatePhone : null,
                VisitStatus = todayAtt != null ? (string)todayAtt.visit_status : "UPCOMING",
                AttendanceStatus = todayAtt != null ? (string)todayAtt.status : "PENDING",
                TodayInstructions = todayAtt != null ? (string?)todayAtt.instructions : null,
                IsDelegated = isDelegated ? 1 : 0,
                DelegatedFromResidentName = isDelegated ? origName : null,
                DelegatedFromResidentPhone = isDelegated ? origPhone : null,
                DelegatedFromResidentAddress = isDelegated ? "Same Building" : null,
                AlternateUserId = isDelegated ? currentResidentId : null,
                IsProviderDelegated = 0,
                DelegatedFromProviderName = (string?)null
            };
        }

        private static async Task<dynamic> MapProviderClientCardAsync(
            IDbConnection conn,
            dynamic sub,
            bool isProviderDelegated,
            string? delegatedFromProviderName = null)
        {
            int subId = (int)sub.subscription_id;
            int resId = (int)sub.resident_id;
            int srvId = (int)sub.service_id;
            int actualProvId = (int)sub.provider_id;

            var resUser = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT user_name, contact_no FROM `User` WHERE user_id = @resId;", new { resId });

            var resAddr = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT area, latitude, longitude FROM Address WHERE user_id = @resId ORDER BY address_id DESC LIMIT 1;", new { resId });

            string serviceName = await conn.ExecuteScalarAsync<string>(
                "SELECT service FROM Service WHERE service_id = @srvId;", new { srvId }) ?? "Service";

            var todayAtt = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT visit_status, status, instructions FROM Attendance WHERE subscription_id = @subId AND attendance_date = CURRENT_DATE();",
                new { subId });

            var resOos = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
                SELECT oos.action AS OosAction, 
                       oos.start_date AS OosStartDate, 
                       oos.end_date AS OosEndDate,
                       alt.name AS AlternateName,
                       alt.phone AS AlternatePhone,
                       alt.address AS AlternateAddress,
                       oos.alternate_user_id AS AlternateUserId
                FROM OutOfStation oos
                LEFT JOIN Alternate alt ON oos.alternate_id = alt.alternate_id
                WHERE oos.user_id = @resId AND oos.status = 'ACTIVE' AND CURRENT_DATE() BETWEEN oos.start_date AND oos.end_date
                LIMIT 1;
            ", new { resId });

            decimal provRating = await conn.ExecuteScalarAsync<decimal?>(
                "SELECT rating FROM ServiceProvider WHERE provider_id = @actualProvId;", new { actualProvId }) ?? 4.8m;

            decimal resLat = 33.65411671m;
            decimal resLon = 73.08904356m;
            string resArea = "Islamabad";
            if (resAddr != null)
            {
                try
                {
                    if (resAddr.latitude != null) resLat = (decimal)resAddr.latitude;
                    if (resAddr.longitude != null) resLon = (decimal)resAddr.longitude;
                    if (resAddr.area != null) resArea = (string)resAddr.area;
                }
                catch { }
            }

            decimal altLat = resLat;
            decimal altLon = resLon;
            string altAddress = "Neighbour House";
            if (resOos != null)
            {
                try
                {
                    if (resOos.AlternateAddress != null) altAddress = (string)resOos.AlternateAddress;
                    if (resOos.AlternateUserId != null)
                    {
                        int altUid = (int)resOos.AlternateUserId;
                        var altAddr = await conn.QueryFirstOrDefaultAsync<dynamic>(
                            "SELECT area, latitude, longitude FROM Address WHERE user_id = @altUid ORDER BY address_id DESC LIMIT 1;", new { altUid });
                        if (altAddr != null)
                        {
                            if (altAddr.latitude != null) altLat = (decimal)altAddr.latitude;
                            if (altAddr.longitude != null) altLon = (decimal)altAddr.longitude;
                            if (altAddr.area != null) altAddress = (string)altAddr.area;
                        }
                    }
                }
                catch { }
            }

            return new
            {
                SubscriptionId = subId,
                RequestId = (int?)sub.request_id,
                ResidentId = resId,
                ResidentName = resUser != null ? (string)resUser.user_name : "Resident",
                ResidentContact = resUser != null ? (string)resUser.contact_no : "",
                ResidentAddress = resArea,
                ResidentLatitude = resLat,
                ResidentLongitude = resLon,
                ProviderId = actualProvId,
                ProviderUserId = (int?)null,
                ServiceId = srvId,
                ServiceName = serviceName,
                ProductDetails = (string)(sub.product_details ?? "Daily Service"),
                Schedule = (string)(sub.schedule ?? "Daily"),
                VisitTime = (string)(sub.visit_time?.ToString() ?? "07:00 AM"),
                VisitEndTime = (string)(sub.visit_end_time?.ToString() ?? "08:00 AM"),
                DailyRate = (decimal)sub.daily_rate,
                StartDate = sub.start_date != null ? Convert.ToDateTime(sub.start_date).ToString("yyyy-MM-dd") : null,
                Status = (string)sub.status,
                CreatedAt = sub.created_at,
                PendingProductDetails = (string?)sub.pending_product_details,
                PendingDailyRate = (decimal?)sub.pending_daily_rate,
                PlanChangeStatus = (string)(sub.plan_change_status ?? "NONE"),
                PlanChangeNotes = (string?)sub.plan_change_notes,
                PlanChangeRequestedAt = sub.plan_change_requested_at,
                LastPaymentDate = sub.last_payment_date,
                PaymentRequestStatus = (string)(sub.payment_request_status ?? "NONE"),
                PaymentRequestedAmount = (decimal)(sub.payment_requested_amount ?? 0.00m),
                PaymentRequestedAt = sub.payment_requested_at,
                ProviderRating = isProviderDelegated ? 4.8m : provRating,
                IsOutOfStation = resOos != null ? 1 : 0,
                OosAction = resOos != null ? (string?)resOos.OosAction : null,
                OosStartDate = resOos != null ? resOos.OosStartDate : null,
                OosEndDate = resOos != null ? resOos.OosEndDate : null,
                AlternateName = resOos != null ? (string?)resOos.AlternateName : null,
                AlternatePhone = resOos != null ? (string?)resOos.AlternatePhone : null,
                AlternateAddress = altAddress,
                AlternateLatitude = altLat,
                AlternateLongitude = altLon,
                VisitStatus = todayAtt != null ? (string)todayAtt.visit_status : "UPCOMING",
                AttendanceStatus = todayAtt != null ? (string)todayAtt.status : "PENDING",
                TodayInstructions = todayAtt != null ? (string?)todayAtt.instructions : null,
                AlternateUserId = resOos != null ? (int?)resOos.AlternateUserId : null,
                IsProviderDelegated = isProviderDelegated ? 1 : 0,
                DelegatedFromProviderName = isProviderDelegated ? delegatedFromProviderName : null
            };
        }

        private static async Task<int> ApprovePlanChangeAsync(IDbConnection conn, int subscriptionId, string? notes)
        {
            string sql = @"
                UPDATE Subscription 
                SET daily_rate = COALESCE(pending_daily_rate, daily_rate),
                    product_details = COALESCE(pending_product_details, product_details),
                    pending_daily_rate = NULL,
                    pending_product_details = NULL,
                    plan_change_status = 'APPROVED',
                    plan_change_notes = @notes
                WHERE subscription_id = @subscriptionId;
            ";
            return await conn.ExecuteAsync(sql, new { subscriptionId, notes });
        }

        private static async Task<int> CounterPlanChangeAsync(
            IDbConnection conn, int subscriptionId, decimal? counterDailyRate, string? counterProductDetails, string? notes)
        {
            string sql = @"
                UPDATE Subscription 
                SET pending_daily_rate = COALESCE(@counterDailyRate, pending_daily_rate),
                    pending_product_details = COALESCE(@counterProductDetails, pending_product_details),
                    plan_change_status = 'COUNTER_OFFER',
                    plan_change_notes = @notes,
                    plan_change_requested_at = NOW()
                WHERE subscription_id = @subscriptionId;
            ";
            return await conn.ExecuteAsync(sql, new { subscriptionId, counterDailyRate, counterProductDetails, notes });
        }

        private static async Task<int> DeclinePlanChangeAsync(IDbConnection conn, int subscriptionId, string? notes)
        {
            string sql = @"
                UPDATE Subscription 
                SET pending_daily_rate = NULL,
                    pending_product_details = NULL,
                    plan_change_status = 'DECLINED',
                    plan_change_notes = @notes
                WHERE subscription_id = @subscriptionId;
            ";
            return await conn.ExecuteAsync(sql, new { subscriptionId, notes });
        }
    }
}
