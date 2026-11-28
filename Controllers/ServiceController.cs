using Microsoft.AspNetCore.Mvc;
using fyp2.Repositories;

namespace fyp2.Controllers
{
    // ============================================================================
    // 🛠️ SERVICE CONTROLLER (/api/service)
    // Endpoints for community services (Milk, Newspaper, Garbage)
    // ============================================================================
    [ApiController]
    [Route("api/[controller]")]
    public class ServiceController : ControllerBase
    {
        private readonly ServiceRepository _serviceRepo;

        public ServiceController(ServiceRepository serviceRepo)
        {
            _serviceRepo = serviceRepo;
        }

        // ========================================================================
        // 📌 ENDPOINT 1: Create a new service
        // 🔗 ROUTE: POST /api/service
        // 📥 INPUT: service name
        // 💾 DATABASE: INSERT into Service table
        // 📤 OUTPUT: 201 Created with serviceId
        // ========================================================================
        [HttpPost]
        public async Task<IActionResult> Create(string service)
        {
            if (string.IsNullOrWhiteSpace(service))
            {
                return BadRequest(new { message = "Service name cannot be empty" });
            }

            int id = await _serviceRepo.Create(service);
            return CreatedAtAction(nameof(GetById), new { id }, new { message = "Service created", serviceId = id });
        }

        // ========================================================================
        // 📌 ENDPOINT 2: Get all services
        // 🔗 ROUTE: GET /api/service
        // 📥 INPUT: None
        // 💾 DATABASE: SELECT * FROM Service
        // 📤 OUTPUT: List of services
        // ========================================================================
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var services = await _serviceRepo.GetAll();
            return Ok(services);
        }

        // ========================================================================
        // 📌 ENDPOINT 3: Get 1 service by ID
        // 🔗 ROUTE: GET /api/service/{id}
        // 📥 INPUT: id
        // 💾 DATABASE: SELECT FROM Service WHERE service_id = @id
        // 📤 OUTPUT: Service object or 404
        // ========================================================================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var service = await _serviceRepo.GetById(id);
            if (service == null)
            {
                return NotFound(new { message = $"Service with ID {id} not found" });
            }
            return Ok(service);
        }

        // ========================================================================
        // 📌 ENDPOINT 4: Update a service
        // 🔗 ROUTE: PUT /api/service/{id}
        // 📥 INPUT: id, service name
        // 💾 DATABASE: UPDATE Service
        // 📤 OUTPUT: Success message
        // ========================================================================
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, string service)
        {
            var rows = await _serviceRepo.Update(id, service);
            if (rows == 0)
            {
                return NotFound(new { message = $"Service with ID {id} not found" });
            }
            return Ok(new { message = "Service updated successfully" });
        }

        // ========================================================================
        // 📌 ENDPOINT 5: Delete a service
        // 🔗 ROUTE: DELETE /api/service/{id}
        // 📥 INPUT: id
        // 💾 DATABASE: DELETE FROM Service
        // 📤 OUTPUT: Success message
        // ========================================================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var rows = await _serviceRepo.Delete(id);
            if (rows == 0)
            {
                return NotFound(new { message = $"Service with ID {id} not found" });
            }
            return Ok(new { message = "Service deleted successfully" });
        }
    }
}
