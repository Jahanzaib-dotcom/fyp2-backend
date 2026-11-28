using Microsoft.AspNetCore.Mvc;
using fyp2.Repositories;

namespace fyp2.Controllers
{
    // ============================================================================
    // 📅 ATTENDANCE CONTROLLER (/api/attendance)
    // Endpoints for calendar history, today's visit workflow, and single-day skips
    // ============================================================================
    [ApiController]
    [Route("api/[controller]")]
    public class AttendanceController : ControllerBase
    {
        private readonly AttendanceRepository _attRepo;

        public AttendanceController(AttendanceRepository attRepo)
        {
            _attRepo = attRepo;
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Returns monthly attendance records for calendar view.
        // 🔗 ROUTE: GET /api/attendance/subscription/1?year=2026&month=2
        // 📥 INPUTS: subscriptionId, year (optional), month (optional).
        // 📤 RETURNS: Array of attendance dates with statuses ('PRESENT', 'ABSENT', 'OUT_OF_STATION').
        // ========================================================================
        [HttpGet("subscription/{subscriptionId}")]
        public async Task<IActionResult> GetBySubscription(int subscriptionId, int? year = null, int? month = null)
        {
            var records = await _attRepo.GetBySubscription(subscriptionId, year, month);
            return Ok(records);
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Returns today's delivery jobs for a provider.
        // 🔗 ROUTE: GET /api/attendance/today/1?date=2026-02-27
        // 📥 INPUTS: providerId, date (optional).
        // 📤 RETURNS: Array of households to visit today on this provider's route.
        // ========================================================================
        [HttpGet("today/{providerId}")]
        public async Task<IActionResult> GetTodayJobs(int providerId, DateTime? date = null)
        {
            var jobs = await _attRepo.GetTodayJobsForProvider(providerId, date);
            return Ok(jobs);
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Returns daily service schedule or past history for a resident.
        // 🔗 ROUTE: GET /api/attendance/resident/1?date=2026-11-13
        // 📥 INPUTS: residentId, date (optional).
        // 📤 RETURNS: Array of scheduled/delivered services with visit status, quantity, and notes.
        // ========================================================================
        [HttpGet("resident/{residentId}")]
        public async Task<IActionResult> GetResidentSchedule(int residentId, DateTime? date = null)
        {
            var items = await _attRepo.GetJobsForResident(residentId, date);
            return Ok(items);
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Updates real-time visit status ("I am Arrived" / "Completed").
        // 🔗 ROUTE: POST /api/attendance/visit
        // 📥 INPUTS: subscriptionId, visitStatus ('ARRIVED', 'APPROVED', 'COMPLETED'), visitDate, status, notes.
        // 💾 SAVES: Updates row in Attendance table (sets status to 'PRESENT' on complete).
        // 📤 RETURNS: Success message.
        // ========================================================================
        [HttpPost("visit")]
        public async Task<IActionResult> MarkVisit(
            int subscriptionId, 
            string visitStatus = "ARRIVED", 
            DateTime? visitDate = null, 
            string? status = null, 
            string? notes = null,
            string? markedBy = null)
        {
            DateTime date = visitDate ?? DateTime.Today;
            int result = await _attRepo.MarkVisit(subscriptionId, date, visitStatus, status, notes, markedBy);
            
            var error = MapMarkVisitError(result);
            if (error != null) return error;

            return Ok(new { message = $"Visit updated to {visitStatus} successfully!" });
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Checks & applies 5-min resident timeout & provider missed slot timeout.
        // 🔗 ROUTE: POST /api/attendance/check-timeouts
        // ========================================================================
        [HttpPost("check-timeouts")]
        public async Task<IActionResult> CheckTimeouts([FromQuery] int? subscriptionId = null)
        {
            await _attRepo.ProcessAttendanceTimeouts(subscriptionId);
            return Ok(new { message = "Attendance timeouts checked and updated successfully!" });
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Resident taps a day on calendar to change quantity or skip that day.
        // 🔗 ROUTE: POST /api/attendance/adjust
        // 📥 INPUTS: subscriptionId, date, isSkipped, quantity, notes.
        // 💾 SAVES: Updates that specific date in Attendance table.
        // 📤 RETURNS: Success message.
        // ========================================================================
        [HttpPost("adjust")]
        public async Task<IActionResult> AdjustDay(
            int subscriptionId, 
            DateTime date, 
            bool isSkipped = false, 
            decimal? quantity = null, 
            string? notes = null)
        {
            try
            {
                int result = await _attRepo.AdjustDay(subscriptionId, date, isSkipped, quantity, notes);
                var error = MapAdjustDayError(result);
                if (error != null) return error;

                return Ok(new { message = "Day schedule updated successfully!" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Resident sends a modification request for a day.
        // 🔗 ROUTE: POST /api/attendance/request-adjustment
        // ========================================================================
        [HttpPost("request-adjustment")]
        public async Task<IActionResult> RequestAdjustment(
            int subscriptionId, 
            DateTime date, 
            bool isSkipped = false, 
            decimal? quantity = null, 
            string? notes = null)
        {
            try
            {
                await _attRepo.RequestAdjustment(subscriptionId, date, isSkipped, quantity, notes);
                return Ok(new { message = "Modification request sent to provider successfully!" });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Provider accepts, declines, or counter-offers a modification request.
        // 🔗 ROUTE: POST /api/attendance/respond-adjustment
        // ========================================================================
        [HttpPost("respond-adjustment")]
        public async Task<IActionResult> RespondAdjustment(
            int subscriptionId, 
            DateTime date, 
            string action, 
            decimal? counterQuantity = null, 
            string? counterNotes = null)
        {
            try
            {
                int rows = await _attRepo.RespondAdjustment(subscriptionId, date, action, counterQuantity, counterNotes);
                if (rows == 0)
                    return NotFound(new { message = "No adjustment request found for this date." });

                return Ok(new { message = $"Adjustment response '{action}' processed successfully!" });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Resident attaches special delivery instructions for a date.
        // 🔗 ROUTE: POST /api/attendance/instructions
        // ========================================================================
        [HttpPost("instructions")]
        public async Task<IActionResult> SaveInstructions(
            [FromQuery] int subscriptionId, 
            [FromQuery] DateTime date, 
            [FromBody] System.Text.Json.JsonElement body)
        {
            string instructions = "";
            if (body.ValueKind == System.Text.Json.JsonValueKind.Object && body.TryGetProperty("instructions", out var instProp))
            {
                instructions = instProp.GetString() ?? "";
            }
            else if (body.ValueKind == System.Text.Json.JsonValueKind.String)
            {
                instructions = body.GetString() ?? "";
            }

            int rows = await _attRepo.SaveInstructions(subscriptionId, date, instructions);
            return Ok(new { message = "Instructions saved successfully!", instructions });
        }

        // ========================================================================
        // 🛠️ PRIVATE ERROR MAPPING HELPERS
        // ========================================================================

        private static IActionResult? MapMarkVisitError(int result)
        {
            return result switch
            {
                -2 => new BadRequestObjectResult(new { message = "Service is not scheduled for this date according to the subscription schedule." }),
                -3 => new BadRequestObjectResult(new { message = "Cannot mark visit before the subscription start date." }),
                <= 0 => new BadRequestObjectResult(new { message = "Subscription is not active or not found." }),
                _ => null
            };
        }

        private static IActionResult? MapAdjustDayError(int result)
        {
            return result switch
            {
                -2 => new BadRequestObjectResult(new { message = "Cannot adjust day: Service is not scheduled for this date." }),
                -3 => new BadRequestObjectResult(new { message = "Cannot adjust date before the subscription start date." }),
                -4 => new BadRequestObjectResult(new { message = "Past dates cannot be changed." }),
                <= 0 => new BadRequestObjectResult(new { message = "Subscription is not active or not found." }),
                _ => null
            };
        }
    }
}
