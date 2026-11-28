using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    public partial class ServiceProviderRepository
    {
        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets nearby providers within radius
        // 📥 INPUT: userId (resident ID), serviceId
        // 💾 DATABASE: Simple queries + C# Haversine distance calculation
        // 📤 OUTPUT: List of nearby providers sorted by distance
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetNearbyProviders(int userId, int serviceId)
        {
            using IDbConnection conn = _db.CreateConnection();

            // Step 1: Get resident's GPS coordinates
            var (found, resLat, resLon) = await GetResidentCoordinatesAsync(conn, userId);
            if (!found) return Enumerable.Empty<dynamic>();

            // Step 2: Get all providers offering this service
            var providers = (await conn.QueryAsync<dynamic>(
                "SELECT * FROM ServiceProvider WHERE service_id = @serviceId;",
                new { serviceId }
            )).ToList();

            string serviceName = await conn.ExecuteScalarAsync<string>(
                "SELECT service FROM Service WHERE service_id = @serviceId LIMIT 1;",
                new { serviceId }
            ) ?? "Service";

            var nearbyList = new List<dynamic>();

            // Step 3: Loop through each provider, get address, and calculate distance in C#
            foreach (var sp in providers)
            {
                int provUserId = (int)sp.user_id;
                int provRadius = (int)sp.service_radius_km;

                var user = await conn.QueryFirstOrDefaultAsync<dynamic>(
                    "SELECT user_name, contact_no, user_image FROM `User` WHERE user_id = @provUserId LIMIT 1;",
                    new { provUserId }
                );

                var provCoord = await conn.QueryFirstOrDefaultAsync<dynamic>(
                    "SELECT area, latitude, longitude FROM Address WHERE user_id = @provUserId ORDER BY address_id DESC LIMIT 1;",
                    new { provUserId }
                );

                if (provCoord == null) continue;

                decimal provLat = (decimal)provCoord.latitude;
                decimal provLon = (decimal)provCoord.longitude;
                string provArea = (string)(provCoord.area ?? "Islamabad");

                double distanceKm = CalculateDistanceKm(resLat, resLon, provLat, provLon);

                if (distanceKm <= provRadius)
                {
                    nearbyList.Add(new
                    {
                        ProviderId = (int)sp.provider_id,
                        UserId = provUserId,
                        UserName = user != null ? (string)(user.user_name ?? "") : "Provider",
                        ContactNo = user != null ? (string)(user.contact_no ?? "") : "",
                        UserImage = user != null ? (string)(user.user_image ?? "") : "",
                        ServiceRadiusKm = provRadius,
                        ServiceName = serviceName,
                        Latitude = provLat,
                        Longitude = provLon,
                        Area = provArea,
                        DistanceKm = distanceKm
                    });
                }
            }

            return nearbyList.OrderBy(p => (double)p.DistanceKm);
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Finds available service providers nearby for a service.
        // 📥 INPUT: residentId, serviceType, selectedDays, fromTime, toTime, radiusKm.
        // 💾 DATABASE: Simple queries + C# filtering for distance, shifts, and 6-resident capacity.
        // 📤 OUTPUT: List of matched providers with distance, available slots, and capacity.
        // ========================================================================
        public async Task<(bool residentFound, IEnumerable<dynamic> providers)> FindProviders(
            int residentId, 
            string serviceType, 
            List<string> selectedDays, 
            string fromTime, 
            string toTime, 
            int radiusKm,
            List<string>? selectedProducts = null,
            string? startDate = null)
        {
            using IDbConnection conn = _db.CreateConnection();

            // 1. Get resident's GPS coordinates
            var (found, resLat, resLon) = await GetResidentCoordinatesAsync(conn, residentId);
            if (!found) return (false, Enumerable.Empty<dynamic>());

            // 2. Resolve service ID and name
            var (targetServiceId, targetServiceName) = ResolveTargetService(serviceType);

            // 3. Get existing subscriptions and pending requests to exclude
            var (activeSubIds, pendingReqIds) = await GetActiveExclusionsAsync(conn, residentId, targetServiceId);

            // 4. Fetch candidate providers offering this service and filter by distance & leave
            var allProviders = (await conn.QueryAsync<dynamic>(
                "SELECT * FROM ServiceProvider WHERE service_id = @targetServiceId;",
                new { targetServiceId }
            )).ToList();

            var nearbyCandidates = await FilterCandidateProvidersAsync(
                conn, allProviders, residentId, activeSubIds, pendingReqIds,
                resLat, resLon, radiusKm, targetServiceName, startDate, selectedDays);

            if (!nearbyCandidates.Any())
            {
                return (true, Enumerable.Empty<dynamic>());
            }

            // 5. Fetch shifts, active subscriptions, and product prices for candidates
            var candidateProviderIds = nearbyCandidates.Select(c => (int)c["provider_id"]).Distinct().ToList();

            var shifts = (await conn.QueryAsync<dynamic>(
                "SELECT shift_id, provider_id, start_time, end_time, days, day FROM Shift WHERE provider_id IN @candidateProviderIds;",
                new { candidateProviderIds }
            )).ToList();

            var activeSubs = (await conn.QueryAsync<dynamic>(
                "SELECT subscription_id, resident_id, provider_id, schedule, visit_time, visit_end_time FROM Subscription WHERE provider_id IN @candidateProviderIds AND status = 'ACTIVE';",
                new { candidateProviderIds }
            )).ToList();

            var providerPrices = (await conn.QueryAsync<dynamic>(
                @"SELECT pp.provider_id, pp.product_id, p.product_name, pp.price 
                  FROM ProviderPrice pp
                  JOIN Product p ON pp.product_id = p.product_id
                  WHERE pp.provider_id IN @candidateProviderIds;",
                new { candidateProviderIds }
            )).ToList();

            // 6. Check product catalog, shift overlap, and 6-resident slot capacity
            var matchedProviders = EvaluateProviderAvailability(
                nearbyCandidates, shifts, activeSubs, providerPrices,
                selectedProducts, selectedDays, fromTime, toTime);

            return (true, matchedProviders);
        }

        // ========================================================================
        // 🛠️ PRIVATE STEP HELPER METHODS FOR DISCOVERY
        // ========================================================================

        private static async Task<(bool found, decimal lat, decimal lon)> GetResidentCoordinatesAsync(IDbConnection conn, int residentId)
        {
            var resCoord = await conn.QueryFirstOrDefaultAsync<(decimal? latitude, decimal? longitude)>(
                "SELECT latitude, longitude FROM Address WHERE user_id = @residentId ORDER BY address_id DESC LIMIT 1;",
                new { residentId }
            );

            if (resCoord.latitude == null || resCoord.longitude == null)
            {
                return (false, 0, 0);
            }

            return (true, resCoord.latitude.Value, resCoord.longitude.Value);
        }

        private static (int serviceId, string serviceName) ResolveTargetService(string? serviceType)
        {
            string cleanType = (serviceType ?? "Milkman").Trim().ToLowerInvariant();

            if (cleanType.Contains("garbage") || cleanType.Contains("waste"))
            {
                return (2, "Garbage Collection");
            }
            if (cleanType.Contains("news") || cleanType.Contains("paper"))
            {
                return (3, "Newspaper Delivery");
            }
            return (1, "Milk Delivery");
        }

        private static async Task<(HashSet<int> activeSubIds, HashSet<int> pendingReqIds)> GetActiveExclusionsAsync(
            IDbConnection conn, int residentId, int targetServiceId)
        {
            var activeSubProviderIds = (await conn.QueryAsync<int>(
                "SELECT provider_id FROM Subscription WHERE resident_id = @residentId AND service_id = @targetServiceId AND status IN ('ACTIVE', 'PAUSED');",
                new { residentId, targetServiceId }
            )).ToHashSet();

            var pendingReqProviderIds = (await conn.QueryAsync<int>(
                "SELECT provider_id FROM ServiceRequest WHERE resident_id = @residentId AND service_id = @targetServiceId AND status = 'PENDING';",
                new { residentId, targetServiceId }
            )).ToHashSet();

            return (activeSubProviderIds, pendingReqProviderIds);
        }

        private static async Task<List<Dictionary<string, object>>> FilterCandidateProvidersAsync(
            IDbConnection conn,
            List<dynamic> allProviders,
            int residentId,
            HashSet<int> activeSubIds,
            HashSet<int> pendingReqIds,
            decimal resLat,
            decimal resLon,
            int radiusKm,
            string targetServiceName,
            string? startDate,
            List<string>? selectedDays)
        {
            var candidates = new List<Dictionary<string, object>>();

            foreach (var sp in allProviders)
            {
                int provId = (int)sp.provider_id;
                int provUserId = (int)sp.user_id;
                int provRadius = (int)sp.service_radius_km;

                // Exclude self, already subscribed, or pending requests
                if (provUserId == residentId) continue;
                if (activeSubIds.Contains(provId)) continue;
                if (pendingReqIds.Contains(provId)) continue;

                // Check if provider is on leave on the requested dates
                bool onLeave = await CheckProviderLeaveAsync(conn, provUserId, startDate, selectedDays);
                if (onLeave) continue;

                var user = await conn.QueryFirstOrDefaultAsync<dynamic>(
                    "SELECT user_name, user_email, contact_no, user_image FROM `User` WHERE user_id = @provUserId LIMIT 1;",
                    new { provUserId }
                );

                var addr = await conn.QueryFirstOrDefaultAsync<(string? area, decimal? latitude, decimal? longitude)>(
                    "SELECT area, latitude, longitude FROM Address WHERE user_id = @provUserId ORDER BY address_id DESC LIMIT 1;",
                    new { provUserId }
                );

                if (addr.latitude == null || addr.longitude == null) continue;

                decimal provLat = addr.latitude.Value;
                decimal provLon = addr.longitude.Value;
                string provArea = addr.area ?? "Islamabad";

                double distanceKm = CalculateDistanceKm(resLat, resLon, provLat, provLon);

                if (distanceKm <= radiusKm && distanceKm <= provRadius)
                {
                    candidates.Add(new Dictionary<string, object>
                    {
                        ["provider_id"] = provId,
                        ["providerId"] = provId,
                        ["user_id"] = provUserId,
                        ["userId"] = provUserId,
                        ["user_name"] = user != null ? (string)(user.user_name ?? "") : "Provider",
                        ["userName"] = user != null ? (string)(user.user_name ?? "") : "Provider",
                        ["user_email"] = user != null ? (string)(user.user_email ?? "") : "",
                        ["userEmail"] = user != null ? (string)(user.user_email ?? "") : "",
                        ["contact_no"] = user != null ? (string)(user.contact_no ?? "") : "",
                        ["contactNo"] = user != null ? (string)(user.contact_no ?? "") : "",
                        ["user_image"] = user != null ? (string)(user.user_image ?? "") : "",
                        ["userImage"] = user != null ? (string)(user.user_image ?? "") : "",
                        ["service_type"] = targetServiceName,
                        ["serviceType"] = targetServiceName,
                        ["service"] = targetServiceName,
                        ["service_radius_km"] = provRadius,
                        ["serviceRadiusKm"] = provRadius,
                        ["area"] = provArea,
                        ["latitude"] = provLat,
                        ["longitude"] = provLon,
                        ["distance"] = distanceKm,
                        ["distanceKm"] = distanceKm
                    });
                }
            }

            return candidates;
        }

        private static async Task<bool> CheckProviderLeaveAsync(
            IDbConnection conn, int provUserId, string? startDate, List<string>? selectedDays)
        {
            DateTime checkDate = DateTime.Today;
            if (!string.IsNullOrWhiteSpace(startDate) && DateTime.TryParse(startDate, out var parsedDate))
            {
                checkDate = parsedDate.Date;
            }

            var deliveryDatesToCheck = new List<DateTime>();
            if (selectedDays != null && selectedDays.Any())
            {
                for (int offset = 0; offset < 7; offset++)
                {
                    DateTime candidateDate = checkDate.AddDays(offset);
                    string dayName = candidateDate.DayOfWeek.ToString().Substring(0, 3).ToLowerInvariant();
                    if (selectedDays.Any(sd => sd.Trim().ToLowerInvariant().StartsWith(dayName)))
                    {
                        deliveryDatesToCheck.Add(candidateDate);
                    }
                }
            }
            if (!deliveryDatesToCheck.Any())
            {
                deliveryDatesToCheck.Add(checkDate);
            }

            foreach (var dateToCheck in deliveryDatesToCheck)
            {
                int oosCount = await conn.ExecuteScalarAsync<int>(@"
                    SELECT COUNT(1) FROM OutOfStation 
                    WHERE user_id = @provUserId 
                      AND status = 'ACTIVE' 
                      AND @dateToCheck BETWEEN start_date AND end_date;
                ", new { provUserId, dateToCheck });

                if (oosCount > 0) return true;
            }

            return false;
        }

        private static List<dynamic> EvaluateProviderAvailability(
            List<Dictionary<string, object>> candidates,
            List<dynamic> shifts,
            List<dynamic> activeSubs,
            List<dynamic> providerPrices,
            List<string>? selectedProducts,
            List<string>? selectedDays,
            string fromTime,
            string toTime)
        {
            TryParseTime(fromTime, out TimeSpan reqFrom);
            TryParseTime(toTime, out TimeSpan reqTo);
            if (reqTo <= reqFrom) reqTo = reqFrom.Add(TimeSpan.FromHours(1));

            int startHour = reqFrom.Hours;
            int endHour = reqTo.Hours;
            if (reqTo.Minutes > 0 || reqTo.Seconds > 0) endHour++;
            if (endHour <= startHour) endHour = startHour + 1;

            var matched = new List<dynamic>();

            foreach (var candidate in candidates)
            {
                int provId = (int)candidate["provider_id"];

                // 1. Product check
                if (!ProviderHasRequestedProducts(provId, providerPrices, selectedProducts))
                {
                    continue;
                }

                // 2. Shift check
                var provShifts = shifts.Where(s => (int)s.provider_id == provId).ToList();
                if (!ProviderShiftsCoverSchedule(provShifts, selectedDays, reqFrom, reqTo))
                {
                    continue;
                }

                // 3. Capacity check: Max 6 clients per 1-hour slot
                var provSubs = activeSubs.Where(s => (int)s.provider_id == provId).ToList();
                int maxBooked = CalculateMaxBookedSlots(provSubs, selectedDays, startHour, endHour);

                if (maxBooked >= 6) continue;

                candidate["slots_available"] = Math.Max(0, 6 - maxBooked);
                candidate["slotsAvailable"] = Math.Max(0, 6 - maxBooked);
                candidate["slots_booked"] = maxBooked;
                candidate["slotsBooked"] = maxBooked;
                candidate["max_capacity"] = 6;
                candidate["maxCapacity"] = 6;

                matched.Add(candidate);
            }

            return matched;
        }

        private static bool ProviderHasRequestedProducts(
            int provId, List<dynamic> providerPrices, List<string>? selectedProducts)
        {
            if (selectedProducts == null || !selectedProducts.Any(p => !string.IsNullOrWhiteSpace(p)))
            {
                return true;
            }

            var provProducts = providerPrices
                .Where(pp => (int)pp.provider_id == provId)
                .Select(pp => (string)(pp.product_name ?? ""))
                .ToList();

            foreach (var reqProd in selectedProducts)
            {
                if (string.IsNullOrWhiteSpace(reqProd)) continue;
                string cleanReq = reqProd.Trim().ToLowerInvariant();

                bool matched = provProducts.Any(pName =>
                {
                    if (string.IsNullOrWhiteSpace(pName)) return false;
                    string cleanP = pName.Trim().ToLowerInvariant();
                    return cleanP == cleanReq || cleanP.Contains(cleanReq) || cleanReq.Contains(cleanP);
                });

                if (!matched) return false;
            }

            return true;
        }

        private static bool ProviderShiftsCoverSchedule(
            List<dynamic> provShifts, List<string>? selectedDays, TimeSpan reqFrom, TimeSpan reqTo)
        {
            if (!provShifts.Any()) return false;

            if (selectedDays != null && selectedDays.Any())
            {
                foreach (var reqDay in selectedDays)
                {
                    bool dayCovered = provShifts.Any(sh =>
                    {
                        string daysStr = (string)(sh.days ?? sh.day ?? "");
                        TimeSpan sStart = (TimeSpan)sh.start_time;
                        TimeSpan sEnd = (TimeSpan)sh.end_time;
                        return ShiftMatchesDay(daysStr, reqDay) && Overlaps(sStart, sEnd, reqFrom, reqTo);
                    });

                    if (!dayCovered) return false;
                }
                return true;
            }

            return provShifts.Any(sh =>
            {
                TimeSpan sStart = (TimeSpan)sh.start_time;
                TimeSpan sEnd = (TimeSpan)sh.end_time;
                return Overlaps(sStart, sEnd, reqFrom, reqTo);
            });
        }

        private static int CalculateMaxBookedSlots(
            List<dynamic> provSubs, List<string>? selectedDays, int startHour, int endHour)
        {
            int maxBooked = 0;
            var daysToCheck = (selectedDays != null && selectedDays.Any())
                ? selectedDays
                : new List<string> { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };

            foreach (var reqDay in daysToCheck)
            {
                for (int h = startHour; h < endHour; h++)
                {
                    TimeSpan slotStart = TimeSpan.FromHours(h);
                    TimeSpan slotEnd = TimeSpan.FromHours(h + 1);

                    int bookedCount = 0;
                    foreach (var sub in provSubs)
                    {
                        string subSched = (string)(sub.schedule ?? "");
                        if (DayMatches(subSched, reqDay))
                        {
                            TryParseTime((string)(sub.visit_time ?? ""), out TimeSpan sStart);
                            TryParseTime((string)(sub.visit_end_time ?? ""), out TimeSpan sEnd);
                            if (sEnd <= sStart) sEnd = sStart.Add(TimeSpan.FromHours(1));

                            if (Overlaps(sStart, sEnd, slotStart, slotEnd))
                            {
                                bookedCount++;
                            }
                        }
                    }

                    if (bookedCount > maxBooked)
                    {
                        maxBooked = bookedCount;
                    }
                }
            }

            return maxBooked;
        }

        // ========================================================================
        // 🛠️ HELPER FUNCTIONS (C# Math & Time parsing)
        // ========================================================================

        public static double CalculateDistanceKm(decimal lat1, decimal lon1, decimal lat2, decimal lon2)
        {
            double rlat1 = Math.PI * (double)lat1 / 180.0;
            double rlat2 = Math.PI * (double)lat2 / 180.0;
            double theta = (double)(lon1 - lon2);
            double rtheta = Math.PI * theta / 180.0;

            double dist = Math.Sin(rlat1) * Math.Sin(rlat2) + Math.Cos(rlat1) * Math.Cos(rlat2) * Math.Cos(rtheta);
            if (dist > 1.0) dist = 1.0;
            dist = Math.Acos(dist);
            dist = dist * 180.0 / Math.PI;
            dist = dist * 60 * 1.1515 * 1.609344;
            return Math.Round(dist, 2);
        }

        public static bool TryParseTime(string input, out TimeSpan time)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                time = TimeSpan.Zero;
                return false;
            }
            if (TimeSpan.TryParse(input, out time)) return true;
            if (DateTime.TryParse(input, out DateTime dt))
            {
                time = dt.TimeOfDay;
                return true;
            }
            time = TimeSpan.Zero;
            return false;
        }

        public static bool Overlaps(TimeSpan shiftStart, TimeSpan shiftEnd, TimeSpan reqFrom, TimeSpan reqTo)
        {
            if (shiftEnd > shiftStart)
            {
                return shiftStart < reqTo && shiftEnd > reqFrom;
            }
            else
            {
                return reqFrom < shiftEnd || reqTo > shiftStart || reqFrom >= shiftStart;
            }
        }

        public static bool ShiftMatchesDay(string shiftDays, string requestedDay)
        {
            return DayMatches(shiftDays, requestedDay);
        }

        public static bool DayMatches(string scheduleDays, string requestedDay)
        {
            if (string.IsNullOrWhiteSpace(scheduleDays) || string.IsNullOrWhiteSpace(requestedDay))
                return false;

            string s = scheduleDays.Trim().ToLowerInvariant();
            string r = requestedDay.Trim().ToLowerInvariant();

            if (s.Contains("daily") || s.Contains("everyday") || s.Contains("all"))
                return true;

            string rPrefix = r.Length >= 3 ? r.Substring(0, 3) : r;
            if (s == r || s.Contains(rPrefix))
                return true;

            if (s.Contains("weekday") && (rPrefix != "sat" && rPrefix != "sun"))
                return true;
            if (s.Contains("weekend") && (rPrefix == "sat" || rPrefix == "sun"))
                return true;

            var tokens = s.Split(new[] { ',', ';', ' ', '/', '|' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (var token in tokens)
            {
                string t = token.Trim();
                string tPrefix = t.Length >= 3 ? t.Substring(0, 3) : t;
                if (t == r || tPrefix == rPrefix)
                    return true;
            }

            return false;
        }
    }
}
