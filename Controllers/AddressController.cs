using Microsoft.AspNetCore.Mvc;
using fyp2.Repositories;

namespace fyp2.Controllers
{
    // ============================================================================
    // 📍 ADDRESS CONTROLLER (/api/address)
    // Manages user locations, GPS coordinates (latitude/longitude), and nearby search
    // ============================================================================
    [ApiController]
    [Route("api/[controller]")]
    public class AddressController : ControllerBase
    {
        private readonly AddressRepository _addressRepo;

        public AddressController(AddressRepository addressRepo)
        {
            _addressRepo = addressRepo;
        }

        // ========================================================================
        // 📌 ENDPOINT 1: Save a new address with GPS coordinates
        // 🔗 ROUTE: POST /api/address
        // 📥 INPUTS: userId, latitude, longitude, area, addressLine
        // 💾 DATABASE: INSERT into Address table
        // 📤 OUTPUT: Created addressId
        // ========================================================================
        [HttpPost]
        public async Task<IActionResult> Create(int userId, decimal latitude, decimal longitude, string? country = null, string? province = null, string? city = null, string? area = null, string? locationType = "Home", string? addressLine = null)
        {
            try
            {
                int addressId = await _addressRepo.Create(userId, latitude, longitude, country, province, city, area, locationType, addressLine);
                return CreatedAtAction(nameof(GetById), new { id = addressId }, new { message = "Address created", addressId });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        // ========================================================================
        // 📌 ENDPOINT 2: Get all addresses in the system
        // 🔗 ROUTE: GET /api/address
        // 📥 INPUTS: None
        // 💾 DATABASE: SELECT * FROM Address
        // 📤 OUTPUT: List of all address records
        // ========================================================================
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var addresses = await _addressRepo.GetAll();
            return Ok(addresses);
        }

        // ========================================================================
        // 📌 ENDPOINT 3: Get single address by its ID
        // 🔗 ROUTE: GET /api/address/{id}
        // 📥 INPUTS: id (address_id)
        // 💾 DATABASE: SELECT FROM Address WHERE address_id = @id
        // 📤 OUTPUT: Address object or 404
        // ========================================================================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var address = await _addressRepo.GetById(id);
            if (address == null)
            {
                return NotFound(new { message = $"Address with ID {id} not found" });
            }
            return Ok(address);
        }

        // ========================================================================
        // 📌 ENDPOINT 4: Get all addresses belonging to a specific user
        // 🔗 ROUTE: GET /api/address/user/{userId}
        // 📥 INPUTS: userId
        // 💾 DATABASE: SELECT FROM Address WHERE user_id = @userId
        // 📤 OUTPUT: List of addresses for this user
        // ========================================================================
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetByUserId(int userId)
        {
            var addresses = await _addressRepo.GetByUserId(userId);
            return Ok(addresses);
        }

        // ========================================================================
        // 📌 ENDPOINT 5: Update an existing address
        // 🔗 ROUTE: PUT /api/address/{id}
        // 📥 INPUTS: id, latitude, longitude, area, addressLine
        // 💾 DATABASE: UPDATE Address
        // 📤 OUTPUT: Success message
        // ========================================================================
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, decimal latitude, decimal longitude, string? country = null, string? province = null, string? city = null, string? area = null, string? locationType = "Home", string? addressLine = null)
        {
            var rows = await _addressRepo.Update(id, latitude, longitude, country, province, city, area, locationType, addressLine);
            if (rows == 0)
            {
                return NotFound(new { message = $"Address with ID {id} not found" });
            }
            return Ok(new { message = "Address updated successfully" });
        }

        // ========================================================================
        // 📌 ENDPOINT 6: Delete an address
        // 🔗 ROUTE: DELETE /api/address/{id}
        // 📥 INPUTS: id
        // 💾 DATABASE: DELETE FROM Address WHERE address_id = @id
        // 📤 OUTPUT: Success message
        // ========================================================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var rows = await _addressRepo.Delete(id);
            if (rows == 0)
            {
                return NotFound(new { message = $"Address with ID {id} not found" });
            }
            return Ok(new { message = "Address deleted successfully" });
        }

        // ========================================================================
        // 📌 ENDPOINT 7: Get nearby candidates for alternates or neighbours
        // 🔗 ROUTE: GET /api/address/nearby?currentUserId=1&role=PROVIDER&service=Milkman
        // 📥 INPUTS: currentUserId, role ('RESIDENT' or 'PROVIDER'), service (optional)
        // 💾 DATABASE: SELECT users with coordinates and area matching criteria
        // 📤 OUTPUT: List of nearby users with names, contacts, and coordinates
        // ========================================================================
        [HttpGet("nearby")]
        public async Task<IActionResult> GetNearby(int currentUserId, string role = "RESIDENT", string? service = null)
        {
            var list = await _addressRepo.GetNearbyUsers(currentUserId, role, service);
            return Ok(list);
        }
    }
}
