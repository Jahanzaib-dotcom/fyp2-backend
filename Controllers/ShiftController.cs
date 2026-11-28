using Microsoft.AspNetCore.Mvc;
using fyp2.Repositories;

namespace fyp2.Controllers
{
    // Data Transfer Object for JSON input
    public class ShiftDto
    {
        public int ProviderId { get; set; }
        public string? StartTime { get; set; }
        public string? EndTime { get; set; }
        public string Days { get; set; } = "Monday,Tuesday,Wednesday,Thursday,Friday,Saturday,Sunday";
        public string? Label { get; set; }
    }

    // ============================================================================
    // ⏰ SHIFT CONTROLLER (/api/shift)
    // Endpoints for managing provider working shifts and hours
    // ============================================================================
    [ApiController]
    [Route("api/[controller]")]
    public class ShiftController : ControllerBase
    {
        private readonly ShiftRepository _shiftRepo;

        public ShiftController(ShiftRepository shiftRepo)
        {
            _shiftRepo = shiftRepo;
        }

        // ========================================================================
        // 📌 ENDPOINT 1: Create a new shift
        // 🔗 ROUTE: POST /api/shift
        // 📥 INPUT: JSON body with providerId, startTime, endTime, days, label
        // 💾 DATABASE: INSERT into Shift table
        // 📤 OUTPUT: 201 Created with shiftId
        // ========================================================================
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] ShiftDto body)
        {
            try
            {
                TimeSpan startTs = ParseTime(body.StartTime, new TimeSpan(7, 0, 0));
                TimeSpan endTs = ParseTime(body.EndTime, new TimeSpan(11, 0, 0));

                int shiftId = await _shiftRepo.Create(body.ProviderId, startTs, endTs, body.Days, body.Label);
                return CreatedAtAction(nameof(GetById), new { id = shiftId }, new { message = "Shift created", shiftId });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // ========================================================================
        // 📌 ENDPOINT 2: Get all shifts
        // 🔗 ROUTE: GET /api/shift
        // 📥 INPUT: None
        // 💾 DATABASE: SELECT * FROM Shift
        // 📤 OUTPUT: List of all shifts
        // ========================================================================
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var shifts = await _shiftRepo.GetAll();
            return Ok(shifts);
        }

        // ========================================================================
        // 📌 ENDPOINT 3: Get 1 shift by ID
        // 🔗 ROUTE: GET /api/shift/{id}
        // 📥 INPUT: id (shift ID)
        // 💾 DATABASE: SELECT FROM Shift WHERE shift_id = @id
        // 📤 OUTPUT: Shift object or 404
        // ========================================================================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var shift = await _shiftRepo.GetById(id);
            if (shift == null)
            {
                return NotFound(new { message = $"Shift with ID {id} not found" });
            }
            return Ok(shift);
        }

        // ========================================================================
        // 📌 ENDPOINT 4: Get shifts for a specific provider
        // 🔗 ROUTE: GET /api/shift/provider/{providerId}
        // 📥 INPUT: providerId
        // 💾 DATABASE: SELECT FROM Shift WHERE provider_id = @providerId
        // 📤 OUTPUT: List of shifts for that provider
        // ========================================================================
        [HttpGet("provider/{providerId}")]
        public async Task<IActionResult> GetByProviderId(int providerId)
        {
            var shifts = await _shiftRepo.GetByProviderId(providerId);
            return Ok(shifts);
        }

        // ========================================================================
        // 📌 ENDPOINT 5: Update a shift
        // 🔗 ROUTE: PUT /api/shift/{id}
        // 📥 INPUT: id, ShiftDto JSON body
        // 💾 DATABASE: UPDATE Shift
        // 📤 OUTPUT: Success message
        // ========================================================================
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, [FromBody] ShiftDto body)
        {
            TimeSpan startTs = ParseTime(body.StartTime, new TimeSpan(7, 0, 0));
            TimeSpan endTs = ParseTime(body.EndTime, new TimeSpan(11, 0, 0));

            var rows = await _shiftRepo.Update(id, body.ProviderId, startTs, endTs, body.Days, body.Label);
            if (rows == 0)
            {
                return NotFound(new { message = $"Shift with ID {id} not found" });
            }
            return Ok(new { message = "Shift updated successfully" });
        }

        // ========================================================================
        // 📌 ENDPOINT 6: Delete a shift
        // 🔗 ROUTE: DELETE /api/shift/{id}
        // 📥 INPUT: id
        // 💾 DATABASE: DELETE FROM Shift WHERE shift_id = @id
        // 📤 OUTPUT: Success message
        // ========================================================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var rows = await _shiftRepo.Delete(id);
            if (rows == 0)
            {
                return NotFound(new { message = $"Shift with ID {id} not found" });
            }
            return Ok(new { message = "Shift deleted successfully" });
        }

        // ========================================================================
        // 🛠️ HELPER: Safe time parsing
        // ========================================================================
        private static TimeSpan ParseTime(string? raw, TimeSpan fallback)
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            if (TimeSpan.TryParse(raw, out TimeSpan ts)) return ts;
            if (DateTime.TryParse(raw, out DateTime dt)) return dt.TimeOfDay;
            return fallback;
        }
    }
}
