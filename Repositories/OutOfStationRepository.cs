using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    // ============================================================================
    // 🏖️ OUT OF STATION REPOSITORY
    // Manages vacation periods (Pause services or route to Alternate) & provider leave.
    // Decomposed into clear, single-purpose helper functions for readability.
    // ============================================================================
    public class OutOfStationRepository
    {
        private readonly SqlConnectionFactory _db;

        public OutOfStationRepository(SqlConnectionFactory db)
        {
            _db = db;
        }

        public async Task ExpireOldOutOfStation()
        {
            try
            {
                using IDbConnection conn = _db.CreateConnection();
                await conn.ExecuteAsync("UPDATE OutOfStation SET status = 'EXPIRED' WHERE status IN ('ACTIVE', 'PENDING') AND end_date < CURRENT_DATE();");
            }
            catch { }
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Records a vacation or leave period.
        // ========================================================================
        public async Task<int> Create(int userId, string userRole, DateTime startDate, DateTime endDate, string action, int? alternateId)
        {
            await ExpireOldOutOfStation();
            using IDbConnection conn = _db.CreateConnection();

            if (startDate.Date > endDate.Date)
            {
                return -1;
            }

            // Step 1: Resolve alternate user ID (if assigned)
            int? alternateUserId = await ResolveAlternateUserIdAsync(conn, alternateId, userId);

            // If action is ALTERNATE but no valid alternate user found, reject
            if (action.ToUpper() == "ALTERNATE" && !alternateUserId.HasValue)
            {
                return -1;
            }

            // Step 2: Prevent duplicate active OOS rows for overlapping date ranges
            int? existingOosId = await CheckOverlappingVacationAsync(conn, userId, startDate, endDate, action, alternateUserId);
            if (existingOosId.HasValue)
            {
                return existingOosId.Value; // Idempotent retry
            }

            string initialStatus = (action.ToUpper() == "ALTERNATE" && alternateUserId.HasValue) ? "PENDING" : "ACTIVE";

            // Step 3: Insert row into OutOfStation table
            string sql = @"
                INSERT INTO OutOfStation (user_id, user_role, start_date, end_date, action, alternate_id, alternate_user_id, status)
                VALUES (@userId, @userRole, @startDate, @endDate, @action, @alternateId, @alternateUserId, @initialStatus);
                SELECT LAST_INSERT_ID();
            ";

            int oosId = await conn.ExecuteScalarAsync<int>(sql, new
            {
                userId,
                userRole,
                startDate,
                endDate,
                action,
                alternateId,
                alternateUserId,
                initialStatus
            });

            // Step 4: Send notifications
            await SendVacationCreationNotificationsAsync(conn, userId, userRole, startDate, endDate, action, alternateUserId, oosId);

            return oosId;
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Responds (Accept/Decline) to an out-of-station request.
        // ========================================================================
        public async Task<dynamic> Respond(int oosId, int alternateUserId, string action)
        {
            await ExpireOldOutOfStation();
            using IDbConnection conn = _db.CreateConnection();

            // Step 1: Fetch and validate the record
            var oos = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT * FROM OutOfStation WHERE oos_id = @oosId LIMIT 1;",
                new { oosId }
            );

            if (oos == null)
            {
                return new { success = false, message = "Out of station request not found." };
            }

            if (((string)oos.status).ToUpperInvariant() != "PENDING")
            {
                return new { success = false, message = $"Request is already {oos.status}." };
            }

            if (oos.alternate_user_id != null && (int)oos.alternate_user_id != alternateUserId)
            {
                return new { success = false, message = "You are not authorized to respond to this delegation." };
            }

            int requesterUserId = (int)oos.user_id;
            int? altId = null;
            if (oos.alternate_id != null)
            {
                altId = (int)oos.alternate_id;
            }

            bool hasAlternateUser = oos.alternate_user_id != null;
            if (!hasAlternateUser && altId.HasValue)
            {
                int validAltId = altId.Value;
                bool authorized = await VerifyAlternateAuthorizationAsync(conn, validAltId, alternateUserId);
                if (!authorized)
                {
                    return new { success = false, message = "You are not authorized to respond to this delegation." };
                }
            }

            // Step 2: Look up names and delivery addresses
            string requesterName = await conn.ExecuteScalarAsync<string>(
                "SELECT user_name FROM `User` WHERE user_id = @requesterUserId LIMIT 1;",
                new { requesterUserId }
            ) ?? "Resident";

            string alternateName = await conn.ExecuteScalarAsync<string>(
                "SELECT user_name FROM `User` WHERE user_id = @alternateUserId LIMIT 1;",
                new { alternateUserId }
            ) ?? "Neighbour";

            string alternateAddress = await ResolveAlternateAddressAsync(conn, alternateUserId, altId);
            string oosRole = (string)(oos.user_role ?? "RESIDENT");

            // Step 3: Handle ACCEPT or DECLINE
            if (action.ToUpper() == "ACCEPT")
            {
                await conn.ExecuteAsync(
                    "UPDATE OutOfStation SET status = 'ACTIVE', alternate_user_id = @alternateUserId WHERE oos_id = @oosId;",
                    new { oosId, alternateUserId }
                );

                await SendAcceptNotificationsAsync(
                    conn, oosRole, requesterUserId, requesterName, alternateName, alternateAddress);

                return new
                {
                    success = true,
                    message = oosRole.ToUpper() == "PROVIDER"
                        ? "Coverage request accepted. Alternate provider is now active."
                        : "Out of station request accepted. Alternate is now active."
                };
            }
            else
            {
                await conn.ExecuteAsync(
                    "UPDATE OutOfStation SET status = 'DECLINED' WHERE oos_id = @oosId;",
                    new { oosId }
                );

                await SendDeclineNotificationsAsync(conn, oosRole, requesterUserId, alternateName);

                return new
                {
                    success = true,
                    message = oosRole.ToUpper() == "PROVIDER"
                        ? "Coverage request declined. Provider notified."
                        : "Out of station request declined. Resident notified."
                };
            }
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets all vacation periods for a user.
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetByUser(int userId)
        {
            await ExpireOldOutOfStation();
            using IDbConnection conn = _db.CreateConnection();

            string sql = "SELECT * FROM OutOfStation WHERE user_id = @userId ORDER BY start_date DESC;";
            var rawList = (await conn.QueryAsync<dynamic>(sql, new { userId })).ToList();

            var result = new List<dynamic>();

            foreach (var item in rawList)
            {
                int? altId = item.alternate_id != null ? (int?)item.alternate_id : null;
                string altName = "";
                string altPhone = "";

                if (altId.HasValue)
                {
                    var alt = await conn.QueryFirstOrDefaultAsync<dynamic>(
                        "SELECT name, phone FROM Alternate WHERE alternate_id = @altId LIMIT 1;",
                        new { altId = altId.Value }
                    );

                    if (alt != null)
                    {
                        altName = (string)(alt.name ?? "");
                        altPhone = (string)(alt.phone ?? "");
                    }
                }

                result.Add(new
                {
                    OosId = (int)item.oos_id,
                    UserId = (int)item.user_id,
                    UserRole = (string)(item.user_role ?? "RESIDENT"),
                    StartDate = (DateTime)item.start_date,
                    EndDate = (DateTime)item.end_date,
                    Action = (string)(item.action ?? "PAUSE"),
                    AlternateId = altId,
                    AlternateName = altName,
                    AlternatePhone = altPhone,
                    Status = (string)(item.status ?? "ACTIVE"),
                    CreatedAt = item.created_at
                });
            }

            return result;
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Cancels an out-of-station vacation period.
        // ========================================================================
        public async Task<int> Cancel(int oosId, int userId)
        {
            using IDbConnection conn = _db.CreateConnection();

            string sql = "UPDATE OutOfStation SET status = 'CANCELLED' WHERE (oos_id = @oosId OR (@oosId = 0 AND status = 'ACTIVE')) AND user_id = @userId;";
            int affected = await conn.ExecuteAsync(sql, new { oosId, userId });

            await SendResumptionNotificationsAsync(conn, userId);

            return affected;
        }

        // ========================================================================
        // 🛠️ PRIVATE HELPER METHODS - NOTIFICATIONS & ALTERNATE RESOLUTION
        // ========================================================================

        private static async Task<int?> ResolveAlternateUserIdAsync(IDbConnection conn, int? alternateId, int userId)
        {
            if (!alternateId.HasValue) return null;

            int? alternateUserId = null;
            try
            {
                var altRecord = await conn.QueryFirstOrDefaultAsync<dynamic>(
                    "SELECT name, phone FROM Alternate WHERE alternate_id = @alternateId LIMIT 1;",
                    new { alternateId }
                );

                if (altRecord != null)
                {
                    string altName = (string)(altRecord.name ?? "");
                    string altPhone = (string)(altRecord.phone ?? "");

                    var userRow = await conn.QueryFirstOrDefaultAsync<dynamic>(
                        "SELECT user_id FROM `User` WHERE user_name = @altName OR contact_no = @altPhone LIMIT 1;",
                        new { altName, altPhone }
                    );

                    if (userRow != null)
                    {
                        alternateUserId = (int)userRow.user_id;
                    }
                }

                if (!alternateUserId.HasValue)
                {
                    var spRow = await conn.QueryFirstOrDefaultAsync<dynamic>(
                        "SELECT user_id FROM ServiceProvider WHERE provider_id = @altIdInt LIMIT 1;",
                        new { altIdInt = alternateId.Value }
                    );
                    if (spRow != null)
                    {
                        alternateUserId = (int)spRow.user_id;
                    }
                }
            }
            catch { }

            // Self-alternate prevention
            if (alternateUserId.HasValue && alternateUserId.Value == userId)
            {
                return null;
            }

            return alternateUserId;
        }

        private static async Task<int?> CheckOverlappingVacationAsync(
            IDbConnection conn, int userId, DateTime startDate, DateTime endDate, string action, int? alternateUserId)
        {
            var existingOos = await conn.QueryFirstOrDefaultAsync<dynamic>(@"
                SELECT oos_id, action, alternate_id, alternate_user_id, start_date, end_date FROM OutOfStation
                WHERE user_id = @userId
                  AND status IN ('ACTIVE', 'PENDING')
                  AND ((@startDate BETWEEN start_date AND end_date) OR (@endDate BETWEEN start_date AND end_date) OR (start_date BETWEEN @startDate AND @endDate))
                LIMIT 1;
            ", new { userId, startDate = startDate.Date, endDate = endDate.Date });

            if (existingOos != null)
            {
                string exAction = (string)(existingOos.action ?? "");
                int? exAltUserId = (int?)existingOos.alternate_user_id;
                DateTime exStart = Convert.ToDateTime(existingOos.start_date).Date;
                DateTime exEnd = Convert.ToDateTime(existingOos.end_date).Date;

                if (string.Equals(exAction, action, StringComparison.OrdinalIgnoreCase) &&
                    exAltUserId == alternateUserId &&
                    exStart == startDate.Date &&
                    exEnd == endDate.Date)
                {
                    return (int)existingOos.oos_id; // Exact identical row reuse
                }

                throw new InvalidOperationException($"An out-of-station period ({exStart:yyyy-MM-dd} to {exEnd:yyyy-MM-dd}, {exAction}) already overlaps with these dates.");
            }

            return null;
        }

        private static async Task<bool> VerifyAlternateAuthorizationAsync(
            IDbConnection conn, int altId, int alternateUserId)
        {
            var altRec = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT name, phone FROM Alternate WHERE alternate_id = @altId LIMIT 1;", new { altId });

            if (altRec == null) return false;

            var matchUser = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT user_id FROM `User` WHERE user_id = @alternateUserId AND (user_name = @name OR contact_no = @phone) LIMIT 1;",
                new { alternateUserId, name = (string)(altRec.name ?? ""), phone = (string)(altRec.phone ?? "") });

            return matchUser != null;
        }

        private static async Task<string> ResolveAlternateAddressAsync(
            IDbConnection conn, int alternateUserId, int? altId)
        {
            string address = await conn.ExecuteScalarAsync<string>(
                "SELECT area FROM Address WHERE user_id = @alternateUserId ORDER BY address_id DESC LIMIT 1;",
                new { alternateUserId }
            ) ?? "";

            if (string.IsNullOrWhiteSpace(address) && altId.HasValue)
            {
                address = await conn.ExecuteScalarAsync<string>(
                    "SELECT address FROM Alternate WHERE alternate_id = @altId LIMIT 1;",
                    new { altId = altId.Value }
                ) ?? "";
            }

            return string.IsNullOrWhiteSpace(address) ? "neighbour house" : address;
        }

        private static async Task SendVacationCreationNotificationsAsync(
            IDbConnection conn, int userId, string userRole, DateTime startDate, DateTime endDate,
            string action, int? alternateUserId, int oosId)
        {
            try
            {
                string requesterName = await conn.ExecuteScalarAsync<string>(
                    "SELECT user_name FROM `User` WHERE user_id = @userId LIMIT 1;",
                    new { userId }
                ) ?? "Resident";

                if (userRole.ToUpper() == "RESIDENT")
                {
                    if (action.ToUpper() == "ALTERNATE" && alternateUserId.HasValue)
                    {
                        string msg = $"{requesterName} requested you to receive their deliveries from {startDate:MMM dd} to {endDate:MMM dd} (OOS_ID: {oosId}).";
                        await conn.ExecuteAsync(@"
                            INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                            VALUES (@alternateUserId, 'Out of Station Delivery Request 🏖️', @msg, 'OUT_OF_STATION', 0, NOW());
                        ", new { alternateUserId = alternateUserId.Value, msg });
                    }
                    else
                    {
                        var subProviderIds = (await conn.QueryAsync<int>(
                            "SELECT provider_id FROM Subscription WHERE resident_id = @userId AND status = 'ACTIVE';",
                            new { userId }
                        )).ToList();

                        foreach (int provId in subProviderIds)
                        {
                            int provUserId = await conn.ExecuteScalarAsync<int>(
                                "SELECT user_id FROM ServiceProvider WHERE provider_id = @provId LIMIT 1;",
                                new { provId }
                            );

                            if (provUserId > 0)
                            {
                                string pauseMsg = $"{requesterName} is out of station (PAUSED). Services paused until {endDate:MMM dd}.";
                                await conn.ExecuteAsync(@"
                                    INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                                    VALUES (@provUserId, 'Resident Out of Station Notice', @pauseMsg, 'ALTERNATE', 0, NOW());
                                ", new { provUserId, pauseMsg });
                            }
                        }
                    }
                }
                else if (userRole.ToUpper() == "PROVIDER")
                {
                    if (action.ToUpper() == "ALTERNATE" && alternateUserId.HasValue)
                    {
                        string msg = $"{requesterName} requested you to cover their service deliveries from {startDate:MMM dd} to {endDate:MMM dd} (OOS_ID: {oosId}).";
                        await conn.ExecuteAsync(@"
                            INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                            VALUES (@alternateUserId, 'Out of Station Coverage Request 🛠️', @msg, 'OUT_OF_STATION', 0, NOW());
                        ", new { alternateUserId = alternateUserId.Value, msg });
                    }
                    else
                    {
                        var residentIds = (await conn.QueryAsync<int>(
                            "SELECT resident_id FROM Subscription WHERE provider_id IN (SELECT provider_id FROM ServiceProvider WHERE user_id = @userId) AND status = 'ACTIVE';",
                            new { userId }
                        )).ToList();

                        foreach (int resId in residentIds)
                        {
                            string leaveMsg = $"{requesterName} is on leave. Services temporarily paused until {endDate:MMM dd}.";
                            await conn.ExecuteAsync(@"
                                INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                                VALUES (@resId, 'Provider Out of Station Notice', @leaveMsg, 'ALTERNATE', 0, NOW());
                            ", new { resId, leaveMsg });
                        }
                    }
                }
            }
            catch { }
        }

        private static async Task SendAcceptNotificationsAsync(
            IDbConnection conn, string oosRole, int requesterUserId, string requesterName,
            string alternateName, string alternateAddress)
        {
            if (oosRole.ToUpper() == "PROVIDER")
            {
                string provMsg = $"{alternateName} accepted your request to cover your service deliveries.";
                await conn.ExecuteAsync(@"
                    INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                    VALUES (@requesterUserId, 'Coverage Request Accepted! 🤝', @provMsg, 'OUT_OF_STATION', 0, NOW());
                ", new { requesterUserId, provMsg });

                var residentIds = (await conn.QueryAsync<int>(
                    "SELECT resident_id FROM Subscription WHERE provider_id IN (SELECT provider_id FROM ServiceProvider WHERE user_id = @requesterUserId) AND UPPER(status) = 'ACTIVE';",
                    new { requesterUserId }
                )).ToList();

                foreach (int resId in residentIds)
                {
                    string resMsg = $"{requesterName} is on leave. Your deliveries will be fulfilled by {alternateName}.";
                    await conn.ExecuteAsync(@"
                        INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                        VALUES (@resId, 'Provider Out of Station Notice', @resMsg, 'ALTERNATE', 0, NOW());
                    ", new { resId, resMsg });
                }
            }
            else
            {
                string resMsg = $"{alternateName} accepted your request to receive your deliveries while you are away.";
                await conn.ExecuteAsync(@"
                    INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                    VALUES (@requesterUserId, 'Out of Station Request Accepted! 🤝', @resMsg, 'OUT_OF_STATION', 0, NOW());
                ", new { requesterUserId, resMsg });

                var subProviderIds = (await conn.QueryAsync<int>(
                    "SELECT provider_id FROM Subscription WHERE resident_id = @requesterUserId AND status = 'ACTIVE';",
                    new { requesterUserId }
                )).ToList();

                foreach (int provId in subProviderIds)
                {
                    int provUserId = await conn.ExecuteScalarAsync<int>(
                        "SELECT user_id FROM ServiceProvider WHERE provider_id = @provId LIMIT 1;",
                        new { provId }
                    );

                    if (provUserId > 0)
                    {
                        string provMsg = $"{requesterName} is out of station. Deliver to {alternateName} at {alternateAddress}.";
                        await conn.ExecuteAsync(@"
                            INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                            VALUES (@provUserId, 'Resident Out of Station Notice', @provMsg, 'ALTERNATE', 0, NOW());
                        ", new { provUserId, provMsg });
                    }
                }
            }
        }

        private static async Task SendDeclineNotificationsAsync(
            IDbConnection conn, string oosRole, int requesterUserId, string alternateName)
        {
            if (oosRole.ToUpper() == "PROVIDER")
            {
                string provMsg = $"{alternateName} declined your request to cover service deliveries.";
                await conn.ExecuteAsync(@"
                    INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                    VALUES (@requesterUserId, 'Coverage Request Declined ⚠️', @provMsg, 'OUT_OF_STATION', 0, NOW());
                ", new { requesterUserId, provMsg });
            }
            else
            {
                string resMsg = $"{alternateName} declined your request to receive deliveries.";
                await conn.ExecuteAsync(@"
                    INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                    VALUES (@requesterUserId, 'Out of Station Request Declined ⚠️', @resMsg, 'OUT_OF_STATION', 0, NOW());
                ", new { requesterUserId, resMsg });
            }
        }

        private static async Task SendResumptionNotificationsAsync(IDbConnection conn, int userId)
        {
            try
            {
                string requesterName = await conn.ExecuteScalarAsync<string>(
                    "SELECT user_name FROM `User` WHERE user_id = @userId LIMIT 1;",
                    new { userId }
                ) ?? "Resident";

                var subProviderIds = (await conn.QueryAsync<int>(
                    "SELECT provider_id FROM Subscription WHERE resident_id = @userId AND status = 'ACTIVE';",
                    new { userId }
                )).ToList();

                foreach (int provId in subProviderIds)
                {
                    int provUserId = await conn.ExecuteScalarAsync<int>(
                        "SELECT user_id FROM ServiceProvider WHERE provider_id = @provId LIMIT 1;",
                        new { provId }
                    );

                    if (provUserId > 0)
                    {
                        string resumeMsg = $"{requesterName} has resumed regular services.";
                        await conn.ExecuteAsync(@"
                            INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                            VALUES (@provUserId, 'Services Resumed', @resumeMsg, 'VISIT', 0, NOW());
                        ", new { provUserId, resumeMsg });
                    }
                }
            }
            catch { }
        }
    }
}
