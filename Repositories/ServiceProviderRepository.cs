using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    // ============================================================================
    // 🚚 SERVICE PROVIDER REPOSITORY (Core)
    // Manages delivery provider profiles (Milkman, Newspaper Boy, Waste Collector)
    //
    // Modular Sub-files:
    // - ServiceProviderRepository.Discovery.cs: GetNearbyProviders, FindProviders, & spatial geometry helpers
    // ============================================================================
    public partial class ServiceProviderRepository
    {
        private readonly SqlConnectionFactory _db;

        public ServiceProviderRepository(SqlConnectionFactory db)
        {
            _db = db;
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Creates a new service provider profile
        // 📥 INPUT: userId, serviceRadiusKm (e.g. 10), serviceId (1=Milk, 2=Garbage, 3=News)
        // 💾 DATABASE: INSERT into ServiceProvider table
        // 📤 OUTPUT: The newly generated provider_id
        // ========================================================================
        public async Task<int> Create(int userId, int serviceRadiusKm, int serviceId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                INSERT INTO ServiceProvider 
                (user_id, service_radius_km, service_id, rating)
                VALUES 
                (@userId, @serviceRadiusKm, @serviceId, 5.0);

                SELECT LAST_INSERT_ID();
            ";
            return await conn.ExecuteScalarAsync<int>(query, new { userId, serviceRadiusKm, serviceId });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets all service providers in the system
        // 📥 INPUT: None
        // 💾 DATABASE: SELECT from ServiceProvider, then look up User and Service details in simple steps
        // 📤 OUTPUT: List of provider cards
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetAll()
        {
            using IDbConnection conn = _db.CreateConnection();

            // Step 1: Query all providers
            var providers = (await conn.QueryAsync<dynamic>(
                "SELECT * FROM ServiceProvider ORDER BY provider_id ASC;"
            )).ToList();

            var result = new List<dynamic>();

            // Step 2: Look up user details and service name for each provider
            foreach (var sp in providers)
            {
                int uId = (int)sp.user_id;
                int sId = (int)sp.service_id;

                var user = await conn.QueryFirstOrDefaultAsync<dynamic>(
                    "SELECT user_name, user_email, contact_no, user_image FROM `User` WHERE user_id = @uId LIMIT 1;",
                    new { uId }
                );

                string serviceName = await conn.ExecuteScalarAsync<string>(
                    "SELECT service FROM Service WHERE service_id = @sId LIMIT 1;",
                    new { sId }
                ) ?? "Service";

                result.Add(new
                {
                    ProviderId = (int)sp.provider_id,
                    UserId = uId,
                    UserName = user != null ? (string)(user.user_name ?? "") : "Provider",
                    UserEmail = user != null ? (string)(user.user_email ?? "") : "",
                    ContactNo = user != null ? (string)(user.contact_no ?? "") : "",
                    UserImage = user != null ? (string)(user.user_image ?? "") : "",
                    ServiceRadiusKm = (int)sp.service_radius_km,
                    ServiceId = sId,
                    ServiceName = serviceName,
                    Rating = (decimal)(sp.rating ?? 5.0m)
                });
            }

            return result;
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets a provider profile by provider_id
        // 📥 INPUT: providerId (e.g. 1)
        // 💾 DATABASE: SELECT from ServiceProvider, then query User and Service
        // 📤 OUTPUT: Provider profile object or null
        // ========================================================================
        public async Task<dynamic?> GetById(int providerId)
        {
            using IDbConnection conn = _db.CreateConnection();

            // Step 1: Get provider record
            var sp = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT * FROM ServiceProvider WHERE provider_id = @providerId LIMIT 1;",
                new { providerId }
            );

            if (sp == null) return null;

            int uId = (int)sp.user_id;
            int sId = (int)sp.service_id;

            // Step 2: Get user info
            var user = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT user_name, user_email, contact_no, user_image FROM `User` WHERE user_id = @uId LIMIT 1;",
                new { uId }
            );

            // Step 3: Get service name
            string serviceName = await conn.ExecuteScalarAsync<string>(
                "SELECT service FROM Service WHERE service_id = @sId LIMIT 1;",
                new { sId }
            ) ?? "Service";

            return new
            {
                ProviderId = (int)sp.provider_id,
                UserId = uId,
                UserName = user != null ? (string)(user.user_name ?? "") : "Provider",
                UserEmail = user != null ? (string)(user.user_email ?? "") : "",
                ContactNo = user != null ? (string)(user.contact_no ?? "") : "",
                UserImage = user != null ? (string)(user.user_image ?? "") : "",
                ServiceRadiusKm = (int)sp.service_radius_km,
                ServiceId = sId,
                ServiceName = serviceName,
                Rating = (decimal)(sp.rating ?? 5.0m)
            };
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets a provider profile by user_id
        // 📥 INPUT: userId (e.g. 3)
        // 💾 DATABASE: SELECT from ServiceProvider, then query User and Service
        // 📤 OUTPUT: Provider profile object or null
        // ========================================================================
        public async Task<dynamic?> GetByUserId(int userId)
        {
            using IDbConnection conn = _db.CreateConnection();

            var sp = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT * FROM ServiceProvider WHERE user_id = @userId LIMIT 1;",
                new { userId }
            );

            if (sp == null) return null;

            int provId = (int)sp.provider_id;
            int sId = (int)sp.service_id;

            var user = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT user_name, user_email, contact_no, user_image FROM `User` WHERE user_id = @userId LIMIT 1;",
                new { userId }
            );

            string serviceName = await conn.ExecuteScalarAsync<string>(
                "SELECT service FROM Service WHERE service_id = @sId LIMIT 1;",
                new { sId }
            ) ?? "Service";

            return new
            {
                ProviderId = provId,
                UserId = userId,
                UserName = user != null ? (string)(user.user_name ?? "") : "Provider",
                UserEmail = user != null ? (string)(user.user_email ?? "") : "",
                ContactNo = user != null ? (string)(user.contact_no ?? "") : "",
                UserImage = user != null ? (string)(user.user_image ?? "") : "",
                ServiceRadiusKm = (int)sp.service_radius_km,
                ServiceId = sId,
                ServiceName = serviceName,
                Rating = (decimal)(sp.rating ?? 5.0m)
            };
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets all providers offering a specific service
        // 📥 INPUT: serviceId (1=Milk, 2=Garbage, 3=News)
        // 💾 DATABASE: Query providers for this service, then look up user names
        // 📤 OUTPUT: List of providers offering this service
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetByServiceId(int serviceId)
        {
            using IDbConnection conn = _db.CreateConnection();

            var providers = (await conn.QueryAsync<dynamic>(
                "SELECT * FROM ServiceProvider WHERE service_id = @serviceId;",
                new { serviceId }
            )).ToList();

            string serviceName = await conn.ExecuteScalarAsync<string>(
                "SELECT service FROM Service WHERE service_id = @serviceId LIMIT 1;",
                new { serviceId }
            ) ?? "Service";

            var result = new List<dynamic>();

            foreach (var sp in providers)
            {
                int uId = (int)sp.user_id;
                var user = await conn.QueryFirstOrDefaultAsync<dynamic>(
                    "SELECT user_name, user_email, contact_no, user_image FROM `User` WHERE user_id = @uId LIMIT 1;",
                    new { uId }
                );

                result.Add(new
                {
                    ProviderId = (int)sp.provider_id,
                    UserId = uId,
                    UserName = user != null ? (string)(user.user_name ?? "") : "Provider",
                    UserEmail = user != null ? (string)(user.user_email ?? "") : "",
                    ContactNo = user != null ? (string)(user.contact_no ?? "") : "",
                    UserImage = user != null ? (string)(user.user_image ?? "") : "",
                    ServiceRadiusKm = (int)sp.service_radius_km,
                    ServiceId = serviceId,
                    ServiceName = serviceName,
                    Rating = (decimal)(sp.rating ?? 5.0m)
                });
            }

            return result;
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Updates provider service radius and service category
        // 📥 INPUT: userId, serviceRadiusKm, serviceId
        // 💾 DATABASE: UPDATE ServiceProvider
        // 📤 OUTPUT: Number of rows updated (1)
        // ========================================================================
        public async Task<int> Update(int userId, int serviceRadiusKm, int serviceId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                UPDATE ServiceProvider
                SET service_radius_km = @serviceRadiusKm,
                    service_id = @serviceId
                WHERE user_id = @userId;
            ";
            return await conn.ExecuteAsync(query, new { userId, serviceRadiusKm, serviceId });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Deletes a provider profile
        // 📥 INPUT: providerId
        // 💾 DATABASE: DELETE FROM ServiceProvider WHERE provider_id = @providerId
        // 📤 OUTPUT: Number of rows deleted (1)
        // ========================================================================
        public async Task<int> Delete(int providerId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = "DELETE FROM ServiceProvider WHERE provider_id = @providerId;";
            return await conn.ExecuteAsync(query, new { providerId });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Saves resident rating and updates provider rating
        // 📥 INPUT: subscriptionId, providerId, residentUserId, rating, review
        // 💾 DATABASE: INSERT into Rating, calculate AVG, UPDATE ServiceProvider
        // 📤 OUTPUT: The new average rating
        // ========================================================================
        public async Task<decimal> AddRating(int subscriptionId, int providerId, int residentUserId, decimal rating, string? review)
        {
            using IDbConnection conn = _db.CreateConnection();

            // 1. If subscriptionId > 0, resolve provider_id and resident_id from Subscription
            if (subscriptionId > 0)
            {
                var subInfo = await conn.QueryFirstOrDefaultAsync<dynamic>(
                    "SELECT provider_id, resident_id FROM Subscription WHERE subscription_id = @subscriptionId LIMIT 1;",
                    new { subscriptionId }
                );
                if (subInfo != null)
                {
                    providerId = (int)subInfo.provider_id;
                    if (residentUserId == 0 && subInfo.resident_id != null)
                    {
                        residentUserId = (int)subInfo.resident_id;
                    }
                }
            }

            // 2. If providerId matches a user_id rather than provider_id, resolve it
            int actualProvId = await conn.ExecuteScalarAsync<int>(
                "SELECT provider_id FROM ServiceProvider WHERE provider_id = @providerId OR user_id = @providerId LIMIT 1;",
                new { providerId }
            );
            if (actualProvId > 0)
            {
                providerId = actualProvId;
            }

            // 3. Save new rating
            string insertSql = @"
                INSERT INTO `Rating` (subscription_id, provider_id, resident_user_id, rating, review)
                VALUES (@subscriptionId, @providerId, @residentUserId, @rating, @review);
            ";
            await conn.ExecuteAsync(insertSql, new { subscriptionId, providerId, residentUserId, rating, review });

            // 4. Recalculate average rating
            string avgSql = "SELECT ROUND(AVG(rating), 1) FROM `Rating` WHERE provider_id = @providerId;";
            decimal newAvg = await conn.ExecuteScalarAsync<decimal>(avgSql, new { providerId });
            if (newAvg <= 0) newAvg = rating;

            // 5. Update provider rating
            await conn.ExecuteAsync(
                "UPDATE ServiceProvider SET rating = @newAvg WHERE provider_id = @providerId;",
                new { newAvg, providerId }
            );

            return newAvg;
        }
    }
}
