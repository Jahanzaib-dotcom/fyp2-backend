using Microsoft.AspNetCore.Mvc;
using fyp2.Repositories;
using System.Text.Json;

namespace fyp2.Controllers
{
    // ============================================================================
    // 🚚 SERVICE PROVIDER CONTROLLER (/api/serviceprovider)
    // Endpoints for discovering providers, checking shifts & capacities, and ratings
    // ============================================================================
    [ApiController]
    [Route("api/[controller]")]
    public class ServiceProviderController : ControllerBase
    {
        private readonly ServiceProviderRepository _providerRepo;

        public ServiceProviderController(ServiceProviderRepository providerRepo)
        {
            _providerRepo = providerRepo;
        }

        // ========================================================================
        // 📌 ENDPOINT 1: Create a service provider profile
        // 🔗 ROUTE: POST /api/serviceprovider
        // 📥 INPUT: userId, serviceRadiusKm, serviceId
        // 💾 DATABASE: INSERT into ServiceProvider table
        // 📤 OUTPUT: 201 Created with providerId
        // ========================================================================
        [HttpPost]
        public async Task<IActionResult> Create(int userId, int serviceRadiusKm, int serviceId)
        {
            try
            {
                int providerId = await _providerRepo.Create(userId, serviceRadiusKm, serviceId);
                return CreatedAtAction(nameof(GetById), new { id = providerId }, new { message = "Provider profile created", providerId });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // ========================================================================
        // 📌 ENDPOINT 2: Get all providers
        // 🔗 ROUTE: GET /api/serviceprovider
        // 📥 INPUT: None
        // 💾 DATABASE: SELECT * FROM ServiceProvider JOIN User, Service
        // 📤 OUTPUT: List of all service providers
        // ========================================================================
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var providers = await _providerRepo.GetAll();
            return Ok(providers);
        }

        // ========================================================================
        // 📌 ENDPOINT 3: Get 1 provider by ID
        // 🔗 ROUTE: GET /api/serviceprovider/{id}
        // 📥 INPUT: id (provider_id)
        // 💾 DATABASE: SELECT FROM ServiceProvider WHERE provider_id = @id
        // 📤 OUTPUT: Provider object or 404
        // ========================================================================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var provider = await _providerRepo.GetById(id);
            if (provider == null)
            {
                return NotFound(new { message = $"Provider with ID {id} not found" });
            }
            return Ok(provider);
        }

        // ========================================================================
        // 📌 ENDPOINT 4: Get provider profile by User ID
        // 🔗 ROUTE: GET /api/serviceprovider/user/{userId}
        // 📥 INPUT: userId
        // 💾 DATABASE: SELECT FROM ServiceProvider WHERE user_id = @userId
        // 📤 OUTPUT: Provider object or 404
        // ========================================================================
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetByUserId(int userId)
        {
            var provider = await _providerRepo.GetByUserId(userId);
            if (provider == null)
            {
                return NotFound(new { message = $"Provider for User ID {userId} not found" });
            }
            return Ok(provider);
        }

        // ========================================================================
        // 📌 ENDPOINT 5: Get all providers offering a specific service
        // 🔗 ROUTE: GET /api/serviceprovider/service/{serviceId}
        // 📥 INPUT: serviceId (1=Milk, 2=Garbage, 3=Newspaper)
        // 💾 DATABASE: SELECT FROM ServiceProvider WHERE service_id = @serviceId
        // 📤 OUTPUT: List of providers offering that service
        // ========================================================================
        [HttpGet("service/{serviceId}")]
        public async Task<IActionResult> GetByServiceId(int serviceId)
        {
            var providers = await _providerRepo.GetByServiceId(serviceId);
            return Ok(providers);
        }

        // ========================================================================
        // 📌 ENDPOINT 6: Get nearby providers for a user
        // 🔗 ROUTE: GET /api/serviceprovider/nearby/{userId}?serviceId=1
        // 📥 INPUT: userId, serviceId
        // 💾 DATABASE: Computes distance using GPS coordinates
        // 📤 OUTPUT: List of nearby providers
        // ========================================================================
        [HttpGet("nearby/{userId}")]
        public async Task<IActionResult> GetNearby(int userId, [FromQuery] int serviceId)
        {
            var nearbyProviders = await _providerRepo.GetNearbyProviders(userId, serviceId);
            return Ok(nearbyProviders);
        }

        // ========================================================================
        // 📌 ENDPOINT 7: Update provider radius and service
        // 🔗 ROUTE: PUT /api/serviceprovider/{userId}
        // 📥 INPUT: userId, serviceRadiusKm, serviceId
        // 💾 DATABASE: UPDATE ServiceProvider
        // 📤 OUTPUT: Success message
        // ========================================================================
        [HttpPut("{userId}")]
        public async Task<IActionResult> Update(int userId, int serviceRadiusKm, int serviceId)
        {
            var rows = await _providerRepo.Update(userId, serviceRadiusKm, serviceId);
            if (rows == 0)
            {
                return NotFound(new { message = $"Provider for User ID {userId} not found" });
            }
            return Ok(new { message = "Provider profile updated successfully" });
        }

        // ========================================================================
        // 📌 ENDPOINT 8: Delete provider
        // 🔗 ROUTE: DELETE /api/serviceprovider/{id}
        // 📥 INPUT: id (provider_id)
        // 💾 DATABASE: DELETE FROM ServiceProvider WHERE provider_id = @id
        // 📤 OUTPUT: Success message
        // ========================================================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var rows = await _providerRepo.Delete(id);
            if (rows == 0)
            {
                return NotFound(new { message = $"Provider with ID {id} not found" });
            }
            return Ok(new { message = "Provider deleted successfully" });
        }

        // ========================================================================
        // 📌 ENDPOINT 9: Search providers near resident matching service, times & capacity
        // 🔗 ROUTES: POST /api/serviceprovider/find-provider, POST /api/residents/find-provider
        // 📥 INPUT: residentId, serviceType, selectedDays, fromTime, toTime, radius
        // 💾 DATABASE: Finds providers within radius, verifies shifts and 6-client limit
        // 📤 OUTPUT: List of matching providers
        // ========================================================================
        [HttpPost("find-provider")]
        [HttpPost("/api/residents/find-provider")]
        [HttpPost("search")]
        [HttpGet("find-provider")]
        [HttpGet("/api/residents/find-provider")]
        public async Task<IActionResult> FindProvider(
            [FromBody] JsonElement? rawBody,
            [FromQuery] int? residentIdQuery,
            [FromQuery] string? serviceTypeQuery,
            [FromQuery] string? fromTimeQuery,
            [FromQuery] string? toTimeQuery,
            [FromQuery] int? radiusKmQuery)
        {
            try
            {
                int residentId = residentIdQuery ?? 1;
                string serviceType = serviceTypeQuery ?? "Milkman";
                string fromTime = fromTimeQuery ?? "06:00 AM";
                string toTime = toTimeQuery ?? "09:00 AM";
                int radiusKm = radiusKmQuery ?? 10;
                List<string> selectedDays = new();
                List<string> selectedProducts = new();
                string? startDate = null;

                if (rawBody.HasValue && rawBody.Value.ValueKind == JsonValueKind.Object)
                {
                    var body = rawBody.Value;
                    residentId = ReadInt(body, "residentId", "ResidentId", fallback: residentId);
                    serviceType = ReadString(body, "serviceType", "ServiceType", fallback: serviceType);
                    fromTime = ReadString(body, "fromTime", "FromTime", fallback: fromTime);
                    toTime = ReadString(body, "toTime", "ToTime", fallback: toTime);
                    radiusKm = ReadRadius(body, fallback: radiusKm);
                    selectedDays = ReadDaysList(body);
                    selectedProducts = ReadStringList(body, "selectedProducts", "SelectedProducts");
                    startDate = ReadString(body, "startDate", "StartDate", fallback: "");
                }

                var (residentFound, providers) = await _providerRepo.FindProviders(residentId, serviceType, selectedDays, fromTime, toTime, radiusKm, selectedProducts, startDate);
                if (!residentFound)
                {
                    return Ok(new
                    {
                        message = "No providers found for your area",
                        providers = Array.Empty<object>()
                    });
                }

                return Ok(new
                {
                    message = "Providers found successfully",
                    providers
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Server error: " + ex.Message });
            }
        }

        // ========================================================================
        // 📌 ENDPOINT 10: Submit a star rating (1-5) and review for a provider
        // 🔗 ROUTE: POST /api/serviceprovider/rate
        // 📥 INPUT: subscriptionId, providerId, residentUserId, rating, review
        // 💾 DATABASE: INSERT into Rating table, updates ServiceProvider.rating average
        // 📤 OUTPUT: Updated average star rating
        // ========================================================================
        [HttpPost("rate")]
        public async Task<IActionResult> RateProvider([FromBody] JsonElement body)
        {
            try
            {
                int subscriptionId = ReadInt(body, "subscriptionId", fallback: 0);
                int providerId = ReadInt(body, "providerId", fallback: 0);
                int residentUserId = ReadInt(body, "residentUserId", fallback: 0);
                decimal rating = ReadDecimal(body, "rating", fallback: 5.0m);
                string? review = body.TryGetProperty("review", out var revProp) ? revProp.GetString() : null;

                decimal newAverage = await _providerRepo.AddRating(subscriptionId, providerId, residentUserId, rating, review);
                return Ok(new { message = "Rating submitted successfully!", rating, newAverageRating = newAverage });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error submitting rating: " + ex.Message });
            }
        }

        // ========================================================================
        // 🛠️ HELPER FUNCTIONS FOR READING JSON INPUTS SAFELY
        // ========================================================================

        private static int ReadInt(JsonElement body, string name1, string name2, int fallback)
        {
            if (body.TryGetProperty(name1, out var p1))
            {
                if (p1.ValueKind == JsonValueKind.Number) return p1.GetInt32();
                if (int.TryParse(p1.GetString(), out var v1)) return v1;
            }
            if (body.TryGetProperty(name2, out var p2))
            {
                if (p2.ValueKind == JsonValueKind.Number) return p2.GetInt32();
                if (int.TryParse(p2.GetString(), out var v2)) return v2;
            }
            return fallback;
        }

        private static int ReadInt(JsonElement body, string name, int fallback)
        {
            if (body.TryGetProperty(name, out var p))
            {
                if (p.ValueKind == JsonValueKind.Number) return p.GetInt32();
                if (int.TryParse(p.GetString(), out var v)) return v;
            }
            return fallback;
        }

        private static decimal ReadDecimal(JsonElement body, string key, decimal fallback)
        {
            if (body.TryGetProperty(key, out var prop))
            {
                if (prop.ValueKind == JsonValueKind.Number) return prop.GetDecimal();
                if (decimal.TryParse(prop.GetString(), out var val)) return val;
            }
            return fallback;
        }

        private static string ReadString(JsonElement body, string name1, string name2, string fallback)
        {
            if (body.TryGetProperty(name1, out var p1) && p1.ValueKind == JsonValueKind.String) return p1.GetString() ?? fallback;
            if (body.TryGetProperty(name2, out var p2) && p2.ValueKind == JsonValueKind.String) return p2.GetString() ?? fallback;
            return fallback;
        }

        private static int ReadRadius(JsonElement body, int fallback)
        {
            if (body.TryGetProperty("radius", out var radProp) || body.TryGetProperty("Radius", out radProp))
            {
                if (radProp.ValueKind == JsonValueKind.Number) return radProp.GetInt32();
                if (radProp.ValueKind == JsonValueKind.String)
                {
                    string str = radProp.GetString() ?? "";
                    var digits = new string(str.Where(char.IsDigit).ToArray());
                    if (int.TryParse(digits, out var val)) return val;
                }
            }
            if (body.TryGetProperty("radiusKm", out var rkmProp) && rkmProp.TryGetInt32(out var rkm)) return rkm;
            return fallback;
        }

        private static List<string> ReadDaysList(JsonElement body)
        {
            var list = new List<string>();
            if ((body.TryGetProperty("selectedDays", out var daysProp) || body.TryGetProperty("SelectedDays", out daysProp)) && daysProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var d in daysProp.EnumerateArray())
                {
                    var s = d.GetString();
                    if (!string.IsNullOrWhiteSpace(s)) list.Add(s);
                }
            }
            return list;
        }

        private static List<string> ReadStringList(JsonElement body, string prop1, string prop2)
        {
            var list = new List<string>();
            if ((body.TryGetProperty(prop1, out var p) || body.TryGetProperty(prop2, out p)) && p.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in p.EnumerateArray())
                {
                    var s = item.GetString();
                    if (!string.IsNullOrWhiteSpace(s)) list.Add(s);
                }
            }
            return list;
        }
    }
}
