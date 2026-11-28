using Microsoft.AspNetCore.Mvc;
using Dapper;
using fyp2.Data;
using System.Data;
using System.Text.Json;
using System.Globalization;

namespace fyp2.Controllers
{
    // ============================================================================
    // 🤝 SERVICE REQUEST CONTROLLER (/api/servicerequest)
    //
    // Handles the complete service agreement lifecycle:
    // 1. Resident creates a service request to a provider (Milkman, Newspaper, etc.)
    // 2. Provider views pending requests
    // 3. Provider accepts request -> creates active Subscription + attendance records
    // 4. Provider rejects request -> notifies resident
    //
    // Written in clean, beginner-friendly C# with small, single-purpose methods.
    // ============================================================================
    [ApiController]
    [Route("api/[controller]")]
    public class ServiceRequestController : ControllerBase
    {
        private readonly SqlConnectionFactory _db;

        public ServiceRequestController(SqlConnectionFactory db)
        {
            _db = db;
        }

        // ========================================================================
        // 📌 ENDPOINT 1: Resident sends a service request to a provider
        // 🔗 ROUTES: POST /api/servicerequest  OR  POST /api/residents/service-request
        // ========================================================================
        [HttpPost]
        [HttpPost("create")]
        [HttpPost("/api/residents/service-request")]
        public async Task<IActionResult> CreateServiceRequest([FromBody] JsonElement body)
        {
            int residentId = ReadInt(body, "residentId", "ResidentId");
            int providerId = ReadInt(body, "providerId", "ProviderId");
            string serviceType = ReadString(body, "serviceType", "ServiceType");

            if (residentId <= 0 || providerId <= 0)
            {
                return BadRequest(new { message = "ResidentId and ProviderId are required." });
            }

            try
            {
                using IDbConnection conn = _db.CreateConnection();

                // 1. Resolve actual provider ID (in case user_id was passed)
                int actualProvId = await ResolveProviderIdAsync(conn, providerId);

                // 2. Resolve service ID (from provider record or service name)
                int serviceId = await ResolveServiceIdAsync(conn, actualProvId, serviceType);

                // 3. Parse dates, delivery window, and optional notes
                string startDate = ReadDate(body, "startDate", "StartDate");
                string selectedDays = ReadDaysList(body, "selectedDays", "SelectedDays");
                string fromTime = NormalizeTimeTo24Hour(ReadString(body, "fromTime", "FromTime"), "06:00:00");
                string toTime = NormalizeTimeTo24Hour(ReadString(body, "toTime", "ToTime"), "11:00:00");
                string notes = ReadString(body, "notes", "Notes");
                string? safeNotes = string.IsNullOrWhiteSpace(notes) ? null : (notes.Length > 500 ? notes.Substring(0, 500) : notes);

                // 4. Save to database
                int requestId = await InsertServiceRequestAsync(
                    conn, residentId, actualProvId, serviceId, startDate, selectedDays, fromTime, toTime, safeNotes);

                // 5. Send notification to provider
                await SendRequestNotificationAsync(conn, actualProvId, residentId, startDate);

                return Ok(new
                {
                    message = "Service request sent successfully!",
                    requestId = requestId,
                    status = "PENDING"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Failed to create service request.", error = ex.Message });
            }
        }

        // ========================================================================
        // 📌 ENDPOINT 2: Get all requests for a resident
        // 🔗 ROUTE: GET /api/servicerequest/resident/{residentId}
        // ========================================================================
        [HttpGet("resident/{residentId}")]
        public async Task<IActionResult> GetRequestsForResident(int residentId)
        {
            using IDbConnection conn = _db.CreateConnection();

            string sql = @"
                SELECT r.*, s.service AS service_name, u.user_name AS provider_name
                FROM ServiceRequest r
                LEFT JOIN Service s ON r.service_id = s.service_id
                LEFT JOIN ServiceProvider sp ON r.provider_id = sp.provider_id
                LEFT JOIN `User` u ON sp.user_id = u.user_id
                WHERE r.resident_id = @ResidentId
                ORDER BY r.request_id DESC;
            ";

            var rows = await conn.QueryAsync<dynamic>(sql, new { ResidentId = residentId });

            var result = rows.Select(r => new
            {
                RequestId = (int)r.request_id,
                ResidentId = (int)r.resident_id,
                ProviderId = (int)r.provider_id,
                ProviderName = (string)(r.provider_name ?? "Service Provider"),
                ServiceId = (int)r.service_id,
                ServiceName = (string)(r.service_name ?? "Daily Service"),
                StartDate = r.start_date != null ? Convert.ToDateTime(r.start_date).ToString("yyyy-MM-dd") : null,
                SelectedDays = (string)(r.selected_days ?? ""),
                FromTime = (string)(r.from_time?.ToString() ?? ""),
                ToTime = (string)(r.to_time?.ToString() ?? ""),
                Status = (string)r.status,
                Notes = (string)(r.notes ?? ""),
                CreatedAt = r.created_at
            });

            return Ok(result);
        }

        // ========================================================================
        // 📌 ENDPOINT 3: Get pending requests for a provider
        // 🔗 ROUTE: GET /api/servicerequest/provider/{providerId}
        // ========================================================================
        [HttpGet("provider/{providerId}")]
        public async Task<IActionResult> GetPendingRequestsForProvider(int providerId)
        {
            using IDbConnection conn = _db.CreateConnection();

            int actualProvId = await ResolveProviderIdAsync(conn, providerId);

            string sql = @"
                SELECT r.*, s.service AS service_name, u.user_name AS resident_name, u.contact_no AS resident_contact,
                       a.area AS resident_area, a.latitude AS resident_lat, a.longitude AS resident_lon
                FROM ServiceRequest r
                LEFT JOIN Service s ON r.service_id = s.service_id
                LEFT JOIN `User` u ON r.resident_id = u.user_id
                LEFT JOIN Address a ON u.user_id = a.user_id
                WHERE r.provider_id = @ProviderId AND r.status = 'PENDING'
                ORDER BY r.request_id DESC;
            ";

            var rows = await conn.QueryAsync<dynamic>(sql, new { ProviderId = actualProvId });

            var result = rows.Select(r => new
            {
                RequestId = (int)r.request_id,
                ResidentId = (int)r.resident_id,
                ResidentName = (string)(r.resident_name ?? "Resident"),
                ResidentContact = (string)(r.resident_contact ?? ""),
                ResidentAddress = (string)(r.resident_area ?? "Islamabad"),
                ResidentLatitude = r.resident_lat != null ? (decimal)r.resident_lat : 33.65411671m,
                ResidentLongitude = r.resident_lon != null ? (decimal)r.resident_lon : 73.08904356m,
                ProviderId = (int)r.provider_id,
                ServiceId = (int)r.service_id,
                ServiceName = (string)(r.service_name ?? "Daily Service"),
                StartDate = r.start_date != null ? Convert.ToDateTime(r.start_date).ToString("yyyy-MM-dd") : null,
                SelectedDays = (string)(r.selected_days ?? ""),
                FromTime = (string)(r.from_time?.ToString() ?? ""),
                ToTime = (string)(r.to_time?.ToString() ?? ""),
                Status = (string)r.status,
                Notes = (string)(r.notes ?? ""),
                CreatedAt = r.created_at
            });

            return Ok(result);
        }

        // ========================================================================
        // 📌 ENDPOINT 4: Provider accepts request -> Subscription is created!
        // 🔗 ROUTE: POST /api/servicerequest/{requestId}/accept
        // ========================================================================
        [HttpPost("{requestId}/accept")]
        public async Task<IActionResult> AcceptRequest(int requestId)
        {
            using IDbConnection conn = _db.CreateConnection();

            // Step 1: Fetch and validate the request
            var (req, validationError) = await ValidateAndFetchRequestAsync(conn, requestId);
            if (validationError != null) return validationError;

            int srvId = (int)req!.service_id;
            int provId = (int)req.provider_id;
            string serviceName = await FetchServiceNameAsync(conn, srvId);
            string providerName = await FetchProviderNameAsync(conn, provId);

            // Step 2: Capacity check (maximum 6 clients per 1-hour slot)
            string? capacityError = await VerifyProviderCapacityAsync(conn, req);
            if (capacityError != null)
            {
                return BadRequest(new { message = capacityError });
            }

            // Step 3: Transactional update: mark ACCEPTED, create Subscription, notify resident
            conn.Open();
            using var tx = conn.BeginTransaction();

            bool marked = await AtomicallyMarkAcceptedAsync(conn, requestId, tx);
            if (!marked)
            {
                tx.Rollback();
                return Conflict(new { message = "Cannot accept request. It is no longer pending or was already accepted/rejected." });
            }

            // Step 4: Create active subscription contracts for this request
            int subId = await CreateSubscriptionsForRequestAsync(conn, req, requestId, serviceName, tx);

            // Step 5: Send acceptance notification to the resident
            await SendAcceptanceNotificationAsync(conn, (int)req.resident_id, providerName, serviceName, tx);

            tx.Commit();

            return Ok(new { message = "Request accepted and subscription activated!", subscriptionId = subId });
        }

        // ========================================================================
        // 📌 ENDPOINT 5: Provider rejects request
        // 🔗 ROUTE: POST /api/servicerequest/{requestId}/reject
        // ========================================================================
        [HttpPost("{requestId}/reject")]
        public async Task<IActionResult> RejectRequest(int requestId)
        {
            using IDbConnection conn = _db.CreateConnection();

            var (req, validationError) = await ValidateAndFetchRequestAsync(conn, requestId);
            if (validationError != null) return validationError;

            int srvId = (int)req!.service_id;
            int provId = (int)req.provider_id;
            string serviceName = await FetchServiceNameAsync(conn, srvId);
            string providerName = await FetchProviderNameAsync(conn, provId);

            // Mark request as REJECTED atomically (only if still PENDING)
            int rowsRejected = await conn.ExecuteAsync(
                "UPDATE ServiceRequest SET status = 'REJECTED' WHERE request_id = @RequestId AND status = 'PENDING';",
                new { RequestId = requestId }
            );

            if (rowsRejected == 0)
            {
                return Conflict(new { message = "Cannot reject request. It is no longer pending." });
            }

            // Notify resident that request was declined
            await SendRejectionNotificationAsync(conn, (int)req.resident_id, providerName, serviceName);

            return Ok(new { message = "Request rejected." });
        }

        // ========================================================================
        // 🛠️ PRIVATE HELPER METHODS - SERVICE REQUEST PROCESSING
        // ========================================================================

        private static async Task<int> ResolveProviderIdAsync(IDbConnection conn, int providerId)
        {
            int actualProvId = await conn.ExecuteScalarAsync<int>(
                "SELECT provider_id FROM ServiceProvider WHERE provider_id = @ProviderId OR user_id = @ProviderId LIMIT 1;",
                new { ProviderId = providerId }
            );
            return actualProvId > 0 ? actualProvId : providerId;
        }

        private static async Task<int> ResolveServiceIdAsync(IDbConnection conn, int providerId, string serviceType)
        {
            int provServiceId = await conn.ExecuteScalarAsync<int>(
                "SELECT service_id FROM ServiceProvider WHERE provider_id = @ProviderId LIMIT 1;",
                new { ProviderId = providerId }
            );
            if (provServiceId > 0) return provServiceId;

            if (!string.IsNullOrWhiteSpace(serviceType))
            {
                string svcSql = "SELECT service_id FROM Service WHERE service = @Service LIMIT 1;";
                var foundId = await conn.ExecuteScalarAsync<int?>(svcSql, new { Service = serviceType.Trim() });
                if (foundId.HasValue) return foundId.Value;

                string fallbackSql = "SELECT service_id FROM Service WHERE service LIKE @Search LIMIT 1;";
                var altId = await conn.ExecuteScalarAsync<int?>(fallbackSql, new { Search = $"%{serviceType.Trim()}%" });
                if (altId.HasValue) return altId.Value;
            }

            return 1; // Default: Milkman
        }

        private static async Task<int> InsertServiceRequestAsync(
            IDbConnection conn,
            int residentId,
            int providerId,
            int serviceId,
            string startDate,
            string selectedDays,
            string fromTime,
            string toTime,
            string? notes)
        {
            string insertSql = @"
                INSERT INTO ServiceRequest 
                (resident_id, provider_id, service_id, start_date, selected_days, from_time, to_time, status, notes)
                VALUES 
                (@ResidentId, @ProviderId, @ServiceId, @StartDate, @SelectedDays, @FromTime, @ToTime, 'PENDING', @Notes);
                SELECT LAST_INSERT_ID();
            ";

            return await conn.ExecuteScalarAsync<int>(insertSql, new
            {
                ResidentId = residentId,
                ProviderId = providerId,
                ServiceId = serviceId,
                StartDate = startDate,
                SelectedDays = selectedDays,
                FromTime = fromTime,
                ToTime = toTime,
                Notes = notes
            });
        }

        private static async Task SendRequestNotificationAsync(IDbConnection conn, int providerId, int residentId, string startDate)
        {
            try
            {
                int? provUserId = await conn.ExecuteScalarAsync<int?>(
                    "SELECT user_id FROM ServiceProvider WHERE provider_id = @ProviderId LIMIT 1;",
                    new { ProviderId = providerId }
                );
                if (!provUserId.HasValue) return;

                string resName = await conn.ExecuteScalarAsync<string>(
                    "SELECT user_name FROM `User` WHERE user_id = @ResidentId LIMIT 1;",
                    new { ResidentId = residentId }
                ) ?? "Resident";

                string notifSql = @"
                    INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                    VALUES (@UserId, 'New Service Request', @Message, 'REQUEST', 0, NOW());
                ";
                await conn.ExecuteAsync(notifSql, new
                {
                    UserId = provUserId.Value,
                    Message = $"{resName} sent a subscription request starting on {startDate}."
                });
            }
            catch { }
        }

        private async Task<(dynamic? req, IActionResult? error)> ValidateAndFetchRequestAsync(IDbConnection conn, int requestId)
        {
            var req = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT * FROM ServiceRequest WHERE request_id = @RequestId LIMIT 1;",
                new { RequestId = requestId }
            );

            if (req == null)
            {
                return (null, NotFound(new { message = "Service request not found." }));
            }

            if (((string)req.status).ToUpperInvariant() != "PENDING")
            {
                return (null, Conflict(new { message = $"Cannot process request. It is already {req.status}." }));
            }

            return (req, null);
        }

        private static async Task<string> FetchServiceNameAsync(IDbConnection conn, int serviceId)
        {
            return await conn.ExecuteScalarAsync<string>(
                "SELECT service FROM Service WHERE service_id = @serviceId LIMIT 1;",
                new { serviceId }
            ) ?? "Service";
        }

        private static async Task<string> FetchProviderNameAsync(IDbConnection conn, int providerId)
        {
            int provUserId = await conn.ExecuteScalarAsync<int>(
                "SELECT user_id FROM ServiceProvider WHERE provider_id = @providerId LIMIT 1;",
                new { providerId }
            );
            return await conn.ExecuteScalarAsync<string>(
                "SELECT user_name FROM `User` WHERE user_id = @provUserId LIMIT 1;",
                new { provUserId }
            ) ?? "Service Provider";
        }

        private static async Task<string?> VerifyProviderCapacityAsync(IDbConnection conn, dynamic req)
        {
            string reqNotesForCap = (string)(req.notes ?? "");
            var capGroupMatches = System.Text.RegularExpressions.Regex.Matches(
                reqNotesForCap,
                @"Group\s+\d+:\s*([^\[]+)\[([^\]-]+)-([^\]]+)\]",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase
            );

            if (capGroupMatches.Count >= 2)
            {
                foreach (System.Text.RegularExpressions.Match gm in capGroupMatches)
                {
                    string gDays = gm.Groups[1].Value.Trim().TrimEnd(';', ' ', ',');
                    string gFrom = NormalizeTimeTo24Hour(gm.Groups[2].Value.Trim(), "07:00:00");
                    string gTo = NormalizeTimeTo24Hour(gm.Groups[3].Value.Trim(), "08:00:00");
                    if (await CheckIfProviderAtCapacity(conn, (int)req.provider_id, gDays, gFrom, gTo))
                    {
                        return $"Cannot accept request. You have reached the maximum capacity of 6 residents for schedule {gDays} [{gFrom}-{gTo}].";
                    }
                }
            }
            else
            {
                bool atCapacity = await CheckIfProviderAtCapacity(
                    conn,
                    (int)req.provider_id,
                    (string)(req.selected_days ?? ""),
                    (string)(req.from_time?.ToString() ?? ""),
                    (string)(req.to_time?.ToString() ?? "")
                );
                if (atCapacity)
                {
                    return "Cannot accept request. You have reached the maximum capacity of 6 residents for this 1-hour time slot (10 mins per resident).";
                }
            }

            return null; // Under capacity
        }

        private static async Task<bool> AtomicallyMarkAcceptedAsync(IDbConnection conn, int requestId, IDbTransaction tx)
        {
            int rowsUpdated = await conn.ExecuteAsync(
                "UPDATE ServiceRequest SET status = 'ACCEPTED' WHERE request_id = @RequestId AND status = 'PENDING';",
                new { RequestId = requestId },
                tx
            );
            return rowsUpdated > 0;
        }

        private static async Task<int> CreateSubscriptionsForRequestAsync(
            IDbConnection conn,
            dynamic req,
            int requestId,
            string serviceName,
            IDbTransaction tx)
        {
            string reqNotes = (string)(req.notes ?? "");
            string productDetails = !string.IsNullOrWhiteSpace(reqNotes) ? reqNotes : $"{serviceName} Service";

            List<dynamic> provPrices = new();
            try
            {
                int provId = (int)req.provider_id;
                provPrices = (await conn.QueryAsync<dynamic>(
                    "SELECT p.product_name, pp.price FROM ProviderPrice pp JOIN Product p ON pp.product_id = p.product_id WHERE pp.provider_id = @provId;",
                    new { provId },
                    tx
                )).ToList();
            }
            catch { }

            decimal defaultCatalogRate = provPrices.Count > 0 ? (decimal)provPrices.First().price : 150.00m;

            string sDate = DateTime.UtcNow.ToString("yyyy-MM-dd");
            try
            {
                if (req.start_date != null)
                {
                    sDate = Convert.ToDateTime(req.start_date).ToString("yyyy-MM-dd");
                }
            }
            catch { }

            var groupMatches = System.Text.RegularExpressions.Regex.Matches(
                reqNotes,
                @"Group\s+\d+:\s*([^\[]+)\[([^\]-]+)-([^\]]+)\]",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase
            );

            string prodSection = CleanProductDescription(productDetails);
            string[] groupProductParts = prodSection.Split(new[] { " | " }, StringSplitOptions.RemoveEmptyEntries);

            string subSql = @"
                INSERT INTO Subscription 
                (request_id, resident_id, provider_id, service_id, start_date, product_details, schedule, visit_time, visit_end_time, daily_rate, status)
                VALUES 
                (@RequestId, @ResidentId, @ProviderId, @ServiceId, @StartDate, @ProductDetails, @Schedule, @VisitTime, @VisitEndTime, @DailyRate, 'ACTIVE');
                SELECT LAST_INSERT_ID();
            ";

            int subId = 0;
            if (groupMatches.Count >= 2)
            {
                for (int i = 0; i < groupMatches.Count; i++)
                {
                    var gm = groupMatches[i];
                    string groupDays = gm.Groups[1].Value.Trim().TrimEnd(';', ' ', ',');
                    string groupFrom = NormalizeTimeTo24Hour(gm.Groups[2].Value.Trim(), "07:00:00");
                    string groupTo = NormalizeTimeTo24Hour(gm.Groups[3].Value.Trim(), "08:00:00");

                    string groupProductDetails = i < groupProductParts.Length ? groupProductParts[i].Trim() : prodSection;
                    if (string.IsNullOrWhiteSpace(groupProductDetails)) groupProductDetails = $"{serviceName} Service";
                    decimal groupDailyRate = CalculateDailyRateForProducts(groupProductDetails, provPrices, defaultCatalogRate);

                    int createdId = await conn.ExecuteScalarAsync<int>(subSql, new
                    {
                        RequestId = requestId,
                        ResidentId = (int)req.resident_id,
                        ProviderId = (int)req.provider_id,
                        ServiceId = (int)req.service_id,
                        StartDate = sDate,
                        ProductDetails = groupProductDetails,
                        Schedule = groupDays,
                        VisitTime = groupFrom,
                        VisitEndTime = groupTo,
                        DailyRate = groupDailyRate
                    }, tx);

                    if (subId == 0) subId = createdId;
                }
            }
            else
            {
                decimal singleDailyRate = CalculateDailyRateForProducts(prodSection, provPrices, defaultCatalogRate);

                subId = await conn.ExecuteScalarAsync<int>(subSql, new
                {
                    RequestId = requestId,
                    ResidentId = (int)req.resident_id,
                    ProviderId = (int)req.provider_id,
                    ServiceId = (int)req.service_id,
                    StartDate = sDate,
                    ProductDetails = !string.IsNullOrWhiteSpace(prodSection) ? prodSection : productDetails,
                    Schedule = (string)(req.selected_days ?? "Daily"),
                    VisitTime = (string)(req.from_time?.ToString() ?? "07:00 AM"),
                    VisitEndTime = (string)(req.to_time?.ToString() ?? "08:00 AM"),
                    DailyRate = singleDailyRate
                }, tx);
            }

            return subId;
        }

        private static string CleanProductDescription(string fullText)
        {
            string section = fullText;
            int groupMarkerIdx = section.IndexOf(" • Group", StringComparison.OrdinalIgnoreCase);
            if (groupMarkerIdx >= 0) section = section.Substring(0, groupMarkerIdx).Trim();

            int noteMarkerIdx = section.IndexOf(" • Note:", StringComparison.OrdinalIgnoreCase);
            if (noteMarkerIdx >= 0) section = section.Substring(0, noteMarkerIdx).Trim();

            return section;
        }

        private static decimal CalculateDailyRateForProducts(string prodDesc, List<dynamic> provPrices, decimal defaultRate)
        {
            if (string.IsNullOrWhiteSpace(prodDesc)) return defaultRate;
            decimal matchedSum = 0m;

            foreach (var pp in provPrices)
            {
                string pName = (string)pp.product_name;
                if (!string.IsNullOrWhiteSpace(pName) && prodDesc.Contains(pName, StringComparison.OrdinalIgnoreCase))
                {
                    decimal unitPrice = (decimal)pp.price;
                    decimal quantity = 1m;
                    var match = System.Text.RegularExpressions.Regex.Match(
                        prodDesc,
                        $@"{System.Text.RegularExpressions.Regex.Escape(pName)}\s*\(\s*(\d+(?:\.\d+)?)\s*(?:L|kg|visit|copy)?\s*\)",
                        System.Text.RegularExpressions.RegexOptions.IgnoreCase
                    );
                    if (match.Success && decimal.TryParse(match.Groups[1].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal parsedQty) && parsedQty > 0m)
                    {
                        quantity = parsedQty;
                    }
                    matchedSum += unitPrice * quantity;
                }
            }

            return matchedSum > 0m ? matchedSum : defaultRate;
        }

        private static async Task SendAcceptanceNotificationAsync(
            IDbConnection conn, int residentId, string providerName, string serviceName, IDbTransaction tx)
        {
            string notifSql = @"
                INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                VALUES (@UserId, 'Service Request Accepted! 🎉', @Message, 'REQUEST', 0, NOW());
            ";
            await conn.ExecuteAsync(notifSql, new
            {
                UserId = residentId,
                Message = $"{providerName} accepted your {serviceName} request. Service is now active!"
            }, tx);
        }

        private static async Task SendRejectionNotificationAsync(
            IDbConnection conn, int residentId, string providerName, string serviceName)
        {
            string notifSql = @"
                INSERT INTO Notification (user_id, title, message, type, is_read, created_at)
                VALUES (@UserId, 'Service Request Declined', @Message, 'REQUEST', 0, NOW());
            ";
            await conn.ExecuteAsync(notifSql, new
            {
                UserId = residentId,
                Message = $"{providerName} was unable to accept your {serviceName} request."
            });
        }

        // ========================================================================
        // 🛠️ GENERAL STRING & TIME HELPERS
        // ========================================================================

        private static async Task<bool> CheckIfProviderAtCapacity(IDbConnection conn, int providerId, string days, string rawFrom, string rawTo)
        {
            var requestedDays = (days ?? "Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday")
                .Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

            Repositories.ServiceProviderRepository.TryParseTime(rawFrom, out TimeSpan reqFrom);
            Repositories.ServiceProviderRepository.TryParseTime(rawTo, out TimeSpan reqTo);
            if (reqTo <= reqFrom) reqTo = reqFrom.Add(TimeSpan.FromHours(1));

            int startHour = reqFrom.Hours;
            int endHour = reqTo.Hours;
            if (reqTo.Minutes > 0 || reqTo.Seconds > 0) endHour++;
            if (endHour <= startHour) endHour = startHour + 1;

            string existingSubsSql = "SELECT schedule, visit_time, visit_end_time FROM Subscription WHERE provider_id = @ProviderId AND status = 'ACTIVE';";
            var providerSubs = (await conn.QueryAsync(existingSubsSql, new { ProviderId = providerId })).ToList();

            foreach (var day in requestedDays)
            {
                for (int h = startHour; h < endHour; h++)
                {
                    TimeSpan slotStart = TimeSpan.FromHours(h);
                    TimeSpan slotEnd = TimeSpan.FromHours(h + 1);

                    int booked = 0;
                    foreach (var sub in providerSubs)
                    {
                        string subSched = (string)(sub.schedule ?? "");
                        if (Repositories.ServiceProviderRepository.DayMatches(subSched, day))
                        {
                            Repositories.ServiceProviderRepository.TryParseTime((string)(sub.visit_time ?? ""), out TimeSpan sStart);
                            Repositories.ServiceProviderRepository.TryParseTime((string)(sub.visit_end_time ?? ""), out TimeSpan sEnd);
                            if (sEnd <= sStart) sEnd = sStart.Add(TimeSpan.FromHours(1));

                            if (Repositories.ServiceProviderRepository.Overlaps(sStart, sEnd, slotStart, slotEnd))
                            {
                                booked++;
                            }
                        }
                    }

                    if (booked >= 6) return true; // Max 6 clients reached
                }
            }
            return false;
        }

        private static int ReadInt(JsonElement body, params string[] names)
        {
            foreach (var name in names)
            {
                if (body.TryGetProperty(name, out var prop))
                {
                    if (prop.ValueKind == JsonValueKind.Number) return prop.GetInt32();
                    if (int.TryParse(prop.GetString(), out var val)) return val;
                }
            }
            return 0;
        }

        private static string ReadString(JsonElement body, params string[] names)
        {
            foreach (var name in names)
            {
                if (body.TryGetProperty(name, out var prop))
                {
                    return prop.GetString() ?? "";
                }
            }
            return "";
        }

        private static string ReadDate(JsonElement body, params string[] names)
        {
            string raw = ReadString(body, names);
            if (DateTime.TryParse(raw, out DateTime dt))
            {
                return dt.ToString("yyyy-MM-dd");
            }
            if (raw.Length >= 10) return raw.Substring(0, 10);
            return DateTime.UtcNow.ToString("yyyy-MM-dd");
        }

        private static string ReadDaysList(JsonElement body, params string[] names)
        {
            foreach (var name in names)
            {
                if (body.TryGetProperty(name, out var prop))
                {
                    if (prop.ValueKind == JsonValueKind.Array)
                    {
                        var list = new List<string>();
                        foreach (var item in prop.EnumerateArray())
                        {
                            var s = item.GetString();
                            if (!string.IsNullOrWhiteSpace(s)) list.Add(s);
                        }
                        return string.Join(",", list);
                    }
                    else if (prop.ValueKind == JsonValueKind.String)
                    {
                        return prop.GetString() ?? "Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday";
                    }
                }
            }
            return "Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday";
        }

        private static string NormalizeTimeTo24Hour(string? rawTime, string defaultTime)
        {
            if (string.IsNullOrWhiteSpace(rawTime)) return defaultTime;
            rawTime = rawTime.Trim();

            if (DateTime.TryParse(rawTime, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt))
            {
                return dt.ToString("HH:mm:ss");
            }
            if (DateTime.TryParse(rawTime, out DateTime dtLocal))
            {
                return dtLocal.ToString("HH:mm:ss");
            }
            if (TimeSpan.TryParse(rawTime, out TimeSpan ts))
            {
                return ts.ToString(@"hh\:mm\:ss");
            }

            try
            {
                bool isPm = rawTime.IndexOf("PM", StringComparison.OrdinalIgnoreCase) >= 0;
                bool isAm = rawTime.IndexOf("AM", StringComparison.OrdinalIgnoreCase) >= 0;
                var clean = new string(rawTime.Where(c => char.IsDigit(c) || c == ':').ToArray());
                var parts = clean.Split(':');
                if (parts.Length > 0 && int.TryParse(parts[0], out int h))
                {
                    int m = parts.Length > 1 && int.TryParse(parts[1], out int parsedM) ? parsedM : 0;
                    if (isPm && h < 12) h += 12;
                    if (isAm && h == 12) h = 0;
                    return $"{h:D2}:{m:D2}:00";
                }
            }
            catch { }

            return defaultTime;
        }
    }
}
