using Microsoft.AspNetCore.Mvc;
using fyp2.Repositories;

namespace fyp2.Controllers
{
    // ============================================================================
    // 💳 PAYMENT CONTROLLER (/api/payments)
    // Formula: Total Payment = Present Days × Daily Rate
    // ============================================================================
    [ApiController]
    [Route("api/[controller]")]
    [Route("api/payments")]
    public class PaymentController : ControllerBase
    {
        private readonly PaymentRepository _payRepo;

        public PaymentController(PaymentRepository payRepo)
        {
            _payRepo = payRepo;
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Returns payment card info (Present Days, Daily Rate, Total).
        // 🔗 ROUTE: GET /api/payments/subscription/1?billingMonth=2026-02
        // 📥 INPUTS: subscriptionId, billingMonth (optional).
        // 📤 RETURNS: Object with PresentDays (e.g. 20), DailyRate (Rs. 200), Total (Rs. 4,000).
        // ========================================================================
        [HttpGet("subscription/{subscriptionId}")]
        public async Task<IActionResult> GetMonthlyPayment(int subscriptionId, string? billingMonth = null)
        {
            if (string.IsNullOrWhiteSpace(billingMonth))
            {
                billingMonth = DateTime.Now.ToString("yyyy-MM");
            }

            var payment = await _payRepo.GetOrCalculateMonthlyPayment(subscriptionId, billingMonth);
            if (payment == null) return NotFound(new { message = "Subscription not found" });
            return Ok(payment);
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Marks a month as PAID (Cash or Online).
        // 🔗 ROUTE: POST /api/payments/confirm
        // 📥 INPUTS: subscriptionId, billingMonth, amount, presentDays, dailyRate, method.
        // 💾 SAVES: Records row in Payment table with status = 'PAID'.
        // 📤 RETURNS: Success message.
        // ========================================================================
        [HttpPost("confirm")]
        public async Task<IActionResult> ConfirmPayment(
            int subscriptionId, 
            string billingMonth, 
            decimal amount, 
            int presentDays, 
            decimal dailyRate, 
            string method = "CASH")
        {
            int rows = await _payRepo.ConfirmPayment(subscriptionId, billingMonth, amount, presentDays, dailyRate, method);
            if (rows <= 0)
            {
                return BadRequest(new { message = "Payment confirmation failed." });
            }
            return Ok(new { message = "Payment confirmed successfully!" });
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Returns unpaid summary & payment request status.
        // 🔗 ROUTE: GET /api/payments/subscription/1/unpaid
        // ========================================================================
        [HttpGet("subscription/{subscriptionId}/unpaid")]
        public async Task<IActionResult> GetUnpaidSummary(int subscriptionId)
        {
            var summary = await _payRepo.GetUnpaidSummary(subscriptionId);
            if (summary == null) return NotFound(new { message = "Subscription not found" });
            return Ok(summary);
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Visitor requests payment from resident.
        // 🔗 ROUTE: POST /api/payments/request
        // ========================================================================
        [HttpPost("request")]
        public async Task<IActionResult> RequestPayment([FromBody] System.Text.Json.JsonElement body)
        {
            int subscriptionId = ReadSubscriptionId(body);
            if (subscriptionId <= 0) return BadRequest(new { message = "Valid subscriptionId is required." });

            decimal amount = 0m;
            if (body.TryGetProperty("amount", out var aProp))
            {
                if (aProp.ValueKind == System.Text.Json.JsonValueKind.Number) amount = aProp.GetDecimal();
                else if (decimal.TryParse(aProp.GetString(), out var aParsed)) amount = aParsed;
            }

            int rows = await _payRepo.RequestPayment(subscriptionId, amount);
            if (rows == 0) return NotFound(new { message = "Subscription not found" });
            return Ok(new { message = $"Payment request for Rs. {amount} sent to resident." });
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Resident taps 'Pay Now'.
        // 🔗 ROUTE: POST /api/payments/resident-pay
        // ========================================================================
        [HttpPost("resident-pay")]
        public async Task<IActionResult> ResidentPay([FromBody] System.Text.Json.JsonElement body)
        {
            int subscriptionId = ReadSubscriptionId(body);
            if (subscriptionId <= 0) return BadRequest(new { message = "Valid subscriptionId is required." });

            int rows = await _payRepo.ResidentPay(subscriptionId);
            if (rows == 0) return NotFound(new { message = "Subscription not found" });
            return Ok(new { message = "Payment marked as paid by resident. Waiting for provider confirmation." });
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Provider confirms receipt of payment.
        // 🔗 ROUTE: POST /api/payments/provider-confirm
        // ========================================================================
        [HttpPost("provider-confirm")]
        public async Task<IActionResult> ProviderConfirm([FromBody] System.Text.Json.JsonElement body)
        {
            int subscriptionId = ReadSubscriptionId(body);
            if (subscriptionId <= 0) return BadRequest(new { message = "Valid subscriptionId is required." });

            string action = body.TryGetProperty("action", out var actProp) ? (actProp.GetString() ?? "CONFIRM") : "CONFIRM";

            int rows = await _payRepo.ProviderConfirmPayment(subscriptionId, action);
            if (rows == 0) return BadRequest(new { message = "No pending payment or outstanding balance to confirm." });
            return Ok(new { message = $"Payment confirmation '{action}' processed successfully." });
        }

        private static int ReadSubscriptionId(System.Text.Json.JsonElement body)
        {
            if (body.TryGetProperty("subscriptionId", out var prop) || body.TryGetProperty("SubscriptionId", out prop))
            {
                if (prop.ValueKind == System.Text.Json.JsonValueKind.Number) return prop.GetInt32();
                if (int.TryParse(prop.GetString(), out int id)) return id;
            }
            return 0;
        }
    }
}
