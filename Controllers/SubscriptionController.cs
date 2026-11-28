using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using fyp2.Repositories;

namespace fyp2.Controllers
{
    // ============================================================================
    // 📋 SUBSCRIPTION CONTROLLER (/api/subscriptions)
    // Manages active delivery agreements between residents and providers.
    // Every endpoint follows 3 simple steps:
    //   1. 📥 INPUT: Read parameters from the URL or JSON body
    //   2. 💾 DATABASE: Call the repository to query or save
    //   3. 📤 OUTPUT: Return clean JSON to the mobile app
    // ============================================================================
    [ApiController]
    [Route("api/[controller]")]
    [Route("api/subscriptions")]
    public class SubscriptionController : ControllerBase
    {
        private readonly SubscriptionRepository _subRepo;
        private readonly PaymentRepository _payRepo;
        private readonly NotificationRepository _notifRepo;

        public SubscriptionController(
            SubscriptionRepository subRepo,
            PaymentRepository payRepo,
            NotificationRepository notifRepo)
        {
            _subRepo = subRepo;
            _payRepo = payRepo;
            _notifRepo = notifRepo;
        }

        // ========================================================================
        // 📌 ENDPOINT 1: Get single subscription details
        // 🔗 ROUTE: GET /api/subscriptions/{id}
        // 📥 INPUT: id (subscription ID)
        // 💾 DATABASE: SELECT from Subscription JOIN User, Service
        // 📤 OUTPUT: Subscription object or 404 NotFound
        // ========================================================================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var sub = await _subRepo.GetById(id);
            if (sub == null) 
            {
                return NotFound(new { message = "Subscription not found" });
            }
            return Ok(sub);
        }

        // ========================================================================
        // 📌 ENDPOINT 2: Get all subscriptions for a resident
        // 🔗 ROUTE: GET /api/subscriptions/resident/{residentId}
        // 📥 INPUT: residentId (e.g. 1)
        // 💾 DATABASE: SELECT resident's own subscriptions + delegated neighbor services
        // 📤 OUTPUT: List of active subscription cards
        // ========================================================================
        [HttpGet("resident/{residentId}")]
        public async Task<IActionResult> GetByResident(int residentId)
        {
            var subs = await _subRepo.GetByResident(residentId);
            return Ok(subs);
        }

        // ========================================================================
        // 📌 ENDPOINT 3: Get all clients assigned to a provider
        // 🔗 ROUTE: GET /api/subscriptions/provider/{providerId}
        // 📥 INPUT: providerId (e.g. 1)
        // 💾 DATABASE: SELECT all active clients for this provider
        // 📤 OUTPUT: List of client delivery cards
        // ========================================================================
        [HttpGet("provider/{providerId}")]
        public async Task<IActionResult> GetByProvider(int providerId)
        {
            var subs = await _subRepo.GetByProvider(providerId);
            return Ok(subs);
        }

        // ========================================================================
        // 📌 ENDPOINT 4: Create a new subscription
        // 🔗 ROUTE: POST /api/subscriptions
        // 📥 INPUT: JSON body with residentId, providerId, serviceId, schedule, dailyRate
        // 💾 DATABASE: INSERT into Subscription table, set ServiceRequest to 'ACCEPTED'
        // 📤 OUTPUT: 200 OK with new subscriptionId
        // ========================================================================
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] JsonElement body)
        {
            // 1. Read input values safely
            int residentId = ReadInt(body, "residentId", 1);
            int providerId = ReadInt(body, "providerId", 1);
            int serviceId = ReadInt(body, "serviceId", 1);
            string productDetails = ReadString(body, "productDetails", "Daily Service");
            string schedule = ReadString(body, "schedule", "Daily");
            string visitTime = ReadString(body, "visitTime", "07:00 AM");
            string visitEndTime = ReadString(body, "visitEndTime", "08:00 AM");
            decimal dailyRate = ReadDecimal(body, "dailyRate", 200.00m);
            int? requestId = ReadNullableInt(body, "requestId");

            // 2. Save new subscription to database
            int subId = await _subRepo.Create(
                requestId, residentId, providerId, serviceId,
                productDetails, schedule, visitTime, visitEndTime, dailyRate
            );

            // 3. Return response
            return Ok(new { message = "Subscription activated successfully!", subscriptionId = subId });
        }

        // ========================================================================
        // 📌 ENDPOINT 5: Update subscription status (ACTIVE, PAUSED)
        // 🔗 ROUTE: PUT /api/subscriptions/{id}/status?status=PAUSED
        // 📥 INPUT: id, status string
        // 💾 DATABASE: UPDATE Subscription SET status = @status
        // 📤 OUTPUT: Success message
        // ========================================================================
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateStatus(int id, string status = "ACTIVE")
        {
            // If cancelling via status endpoint, verify unpaid dues first
            if (status.Equals("CANCELLED", StringComparison.OrdinalIgnoreCase))
            {
                var duesError = await VerifyZeroOutstandingDuesAsync(id);
                if (duesError != null) return duesError;
            }

            await _subRepo.UpdateStatus(id, status);
            return Ok(new { message = $"Subscription status updated to {status}" });
        }

        // ========================================================================
        // 📌 ENDPOINT 6: Cancel subscription (verifies zero unpaid balance first)
        // 🔗 ROUTE: POST /api/subscriptions/{id}/cancel
        // 📥 INPUT: id (subscription ID)
        // 💾 DATABASE: 1. Checks unpaid dues. 2. Sets status = 'CANCELLED'. 3. Sends alerts.
        // 📤 OUTPUT: Success confirmation or BadRequest if unpaid dues remain
        // ========================================================================
        [HttpPost("{id}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
            // Step 1: Check if there is any pending unpaid bill
            var duesError = await VerifyZeroOutstandingDuesAsync(id);
            if (duesError != null) return duesError;

            // Step 2: Fetch subscription info so we know who to notify
            var sub = await _subRepo.GetById(id);
            if (sub == null) 
            {
                return NotFound(new { message = "Subscription not found." });
            }

            // Step 3: Mark subscription as CANCELLED in database
            int rows = await _subRepo.CancelSubscription(id);
            if (rows == 0) 
            {
                return NotFound(new { message = "Subscription not found." });
            }

            // Step 4: Send cancellation notifications
            await SendCancellationNotificationsAsync(sub);

            return Ok(new { message = "Subscription cancelled successfully. All cards will be removed." });
        }

        // ========================================================================
        // 📌 ENDPOINT 7: Update ongoing plan details (quantity, price, schedule)
        // 🔗 ROUTE: PUT /api/subscriptions/{id}/plan
        // 📥 INPUT: id, dailyRate, productDetails, optional schedule and visit times
        // 💾 DATABASE: UPDATE Subscription SET daily_rate = ..., product_details = ...
        // 📤 OUTPUT: Success message
        // ========================================================================
        [HttpPut("{id}/plan")]
        public async Task<IActionResult> UpdatePlan(int id, [FromBody] JsonElement body)
        {
            decimal dailyRate = ReadDecimal(body, "dailyRate", 0m);
            string productDetails = ReadString(body, "productDetails", "");
            string? schedule = ReadNullableString(body, "schedule");
            string? visitTime = ReadNullableString(body, "visitTime");
            string? visitEndTime = ReadNullableString(body, "visitEndTime");

            await _subRepo.UpdatePlan(id, dailyRate, productDetails, schedule, visitTime, visitEndTime);
            return Ok(new { message = "Subscription plan updated successfully" });
        }

        // ========================================================================
        // 📌 ENDPOINT 8: Resident submits a plan modification request to provider
        // 🔗 ROUTE: POST /api/subscriptions/{id}/plan/request
        // 📥 INPUT: id, dailyRate, productDetails
        // 💾 DATABASE: Sets pending_daily_rate and plan_change_status = 'REQUESTED'
        // 📤 OUTPUT: Confirmation message
        // ========================================================================
        [HttpPost("{id}/plan/request")]
        public async Task<IActionResult> RequestPlanChange(int id, [FromBody] JsonElement body)
        {
            decimal dailyRate = ReadDecimal(body, "dailyRate", 0m);
            string productDetails = ReadString(body, "productDetails", "");

            int rows = await _subRepo.RequestPlanChange(id, dailyRate, productDetails);
            if (rows == 0) 
            {
                return NotFound(new { message = "Subscription not found." });
            }

            return Ok(new { message = "Plan change request submitted to provider for confirmation." });
        }

        // ========================================================================
        // 📌 ENDPOINT 9: Provider or Resident responds to plan change request
        // 🔗 ROUTE: POST /api/subscriptions/{id}/plan/respond
        // 📥 INPUT: id, action ("APPROVE", "COUNTER", "DECLINE"), optional counter details
        // 💾 DATABASE: Updates or accepts pending plan changes
        // 📤 OUTPUT: Confirmation message
        // ========================================================================
        [HttpPost("{id}/plan/respond")]
        public async Task<IActionResult> RespondToPlanChange(int id, [FromBody] JsonElement body)
        {
            string action = ReadString(body, "action", "APPROVE");
            decimal? counterDailyRate = ReadNullableDecimal(body, "counterDailyRate");
            string? counterProductDetails = ReadNullableString(body, "counterProductDetails");
            string? notes = ReadNullableString(body, "notes");

            int rows = await _subRepo.RespondToPlanChange(id, action, counterDailyRate, counterProductDetails, notes);
            if (rows == 0) 
            {
                return NotFound(new { message = "Subscription not found or action could not be processed." });
            }

            return Ok(new { message = $"Plan change response '{action}' processed successfully." });
        }

        // ========================================================================
        // 🛠️ SIMPLE BEGINNER-FRIENDLY HELPERS & JSON READERS
        // ========================================================================

        private async Task<IActionResult?> VerifyZeroOutstandingDuesAsync(int subscriptionId)
        {
            var unpaid = await _payRepo.GetUnpaidSummary(subscriptionId);
            if (unpaid != null && unpaid.UnpaidAmount > 0)
            {
                return BadRequest(new 
                { 
                    message = $"Cannot cancel subscription. Outstanding balance of Rs. {unpaid.UnpaidAmount} must be cleared first.",
                    unpaidAmount = unpaid.UnpaidAmount,
                    unpaidDays = unpaid.UnpaidDays
                });
            }
            return null;
        }

        private async Task SendCancellationNotificationsAsync(dynamic sub)
        {
            int residentId = (int)sub.ResidentId;
            string serviceName = (string)sub.ServiceName;
            await _notifRepo.Create(
                residentId,
                "Subscription Cancelled",
                $"Your subscription for {serviceName} has been cancelled. All dues were settled.",
                "VISIT"
            );

            if (sub.ProviderUserId != null)
            {
                int providerUserId = (int)sub.ProviderUserId;
                if (providerUserId > 0)
                {
                    await _notifRepo.Create(
                        providerUserId,
                        "Subscription Cancelled",
                        $"The subscription for {serviceName} with resident {sub.ResidentName} has been cancelled.",
                        "VISIT"
                    );
                }
            }
        }

        private static int ReadInt(JsonElement body, string key, int fallback = 0)
        {
            if (body.TryGetProperty(key, out var prop))
            {
                if (prop.ValueKind == JsonValueKind.Number) return prop.GetInt32();
                if (int.TryParse(prop.GetString(), out var val)) return val;
            }
            return fallback;
        }

        private static int? ReadNullableInt(JsonElement body, string key)
        {
            if (body.TryGetProperty(key, out var prop) && prop.ValueKind != JsonValueKind.Null)
            {
                if (prop.ValueKind == JsonValueKind.Number) return prop.GetInt32();
                if (int.TryParse(prop.GetString(), out var val)) return val;
            }
            return null;
        }

        private static decimal ReadDecimal(JsonElement body, string key, decimal fallback = 0m)
        {
            if (body.TryGetProperty(key, out var prop))
            {
                if (prop.ValueKind == JsonValueKind.Number) return prop.GetDecimal();
                if (decimal.TryParse(prop.GetString(), out var val)) return val;
            }
            return fallback;
        }

        private static decimal? ReadNullableDecimal(JsonElement body, string key)
        {
            if (body.TryGetProperty(key, out var prop) && prop.ValueKind != JsonValueKind.Null)
            {
                if (prop.ValueKind == JsonValueKind.Number) return prop.GetDecimal();
                if (decimal.TryParse(prop.GetString(), out var val)) return val;
            }
            return null;
        }

        private static string ReadString(JsonElement body, string key, string fallback = "")
        {
            if (body.TryGetProperty(key, out var prop) && prop.ValueKind == JsonValueKind.String)
            {
                return prop.GetString() ?? fallback;
            }
            return fallback;
        }

        private static string? ReadNullableString(JsonElement body, string key)
        {
            if (body.TryGetProperty(key, out var prop) && prop.ValueKind == JsonValueKind.String)
            {
                return prop.GetString();
            }
            return null;
        }
    }
}
