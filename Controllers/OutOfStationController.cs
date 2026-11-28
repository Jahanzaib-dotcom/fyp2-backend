using Microsoft.AspNetCore.Mvc;
using fyp2.Repositories;

namespace fyp2.Controllers
{
    // ============================================================================
    // 🏖️ OUT OF STATION CONTROLLER (/api/outofstation)
    // Endpoints for resident vacations (Pause or Alternate) & provider leave
    // ============================================================================
    [ApiController]
    [Route("api/[controller]")]
    public class OutOfStationController : ControllerBase
    {
        private readonly OutOfStationRepository _oosRepo;

        public OutOfStationController(OutOfStationRepository oosRepo)
        {
            _oosRepo = oosRepo;
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Gets active vacation periods for a user.
        // 🔗 ROUTE: GET /api/outofstation/user/1
        // 📥 INPUTS: userId.
        // 📤 RETURNS: Array of vacation dates and assigned alternates.
        // ========================================================================
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetByUser(int userId)
        {
            var list = await _oosRepo.GetByUser(userId);
            return Ok(list);
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Sets vacation dates and chooses Pause or Alternate.
        // 🔗 ROUTE: POST /api/outofstation
        // 📥 INPUTS: userId, userRole, startDate, endDate, action ('PAUSE'/'ALTERNATE'), alternateId.
        // 💾 SAVES: Writes to OutOfStation table.
        // 📤 RETURNS: The new oosId.
        // ========================================================================
        [HttpPost]
        public async Task<IActionResult> Create(
            int userId, 
            string userRole, 
            DateTime startDate, 
            DateTime endDate, 
            string action = "PAUSE", 
            int? alternateId = null)
        {
            try
            {
                int oosId = await _oosRepo.Create(userId, userRole, startDate, endDate, action, alternateId);
                if (oosId <= 0)
                {
                    return BadRequest(new { message = "Could not activate Out of Station. Please verify dates and ensure a valid alternate is assigned." });
                }
                return Ok(new { message = "Out of Station saved successfully!", oosId });
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Responds (Accept/Decline) to an out-of-station request.
        // 🔗 ROUTE: POST /api/outofstation/respond
        // 📥 INPUTS: oosId, alternateUserId, action ('ACCEPT'/'DECLINE').
        // ========================================================================
        [HttpPost("respond")]
        public async Task<IActionResult> Respond(int oosId, int alternateUserId, string action)
        {
            var result = await _oosRepo.Respond(oosId, alternateUserId, action);
            if (result.success == false)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }

        // ========================================================================
        // 📌 WHAT THIS ENDPOINT DOES: Cancels a vacation period.
        // 🔗 ROUTE: DELETE /api/outofstation/1?userId=1
        // 📥 INPUTS: id, userId.
        // 💾 SAVES: Marks status as 'CANCELLED' in OutOfStation table.
        // 📤 RETURNS: Success message.
        // ========================================================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> Cancel(int id, int userId)
        {
            int affected = await _oosRepo.Cancel(id, userId);
            if (affected <= 0)
            {
                return BadRequest(new { message = "Could not cancel Out of Station period or record not found" });
            }
            return Ok(new { message = "Out of Station period cancelled" });
        }
    }
}
