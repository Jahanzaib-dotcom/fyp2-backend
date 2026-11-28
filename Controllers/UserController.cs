using Microsoft.AspNetCore.Mvc;
using fyp2.Repositories;

namespace fyp2.Controllers
{
    // ============================================================================
    // 👤 USER CONTROLLER (/api/user)
    // Endpoints for user profiles, settings, and proximity alert radius
    // ============================================================================
    [ApiController]
    [Route("api/[controller]")]
    public class UserController : ControllerBase
    {
        private readonly UserRepository _userRepo;

        public UserController(UserRepository userRepo)
        {
            _userRepo = userRepo;
        }

        // ========================================================================
        // 📌 ENDPOINT 1: Create a user
        // 🔗 ROUTE: POST /api/user
        // 📥 INPUT: userName, userEmail, userPassword, role
        // 💾 DATABASE: INSERT into User table
        // 📤 OUTPUT: 201 Created with userId
        // ========================================================================
        [HttpPost]
        public async Task<IActionResult> Create(string userName, string userEmail, string userPassword, string role = "RESIDENT", string? gender = null, string? contactNo = null, string? userImage = null)
        {
            if (string.IsNullOrWhiteSpace(userEmail) || string.IsNullOrWhiteSpace(userPassword))
            {
                return BadRequest(new { message = "Email and password are required." });
            }

            var existingUser = await _userRepo.GetUserByEmail(userEmail);
            if (existingUser != null)
            {
                return BadRequest(new { message = "Email already registered." });
            }

            int id = await _userRepo.CreateUser(userName, userEmail, userPassword, role, gender, contactNo, userImage);
            return CreatedAtAction(nameof(GetById), new { id }, new { message = "User created successfully", userId = id });
        }

        // ========================================================================
        // 📌 ENDPOINT 2: Get all users
        // 🔗 ROUTE: GET /api/user
        // 📥 INPUT: None
        // 💾 DATABASE: SELECT * FROM User
        // 📤 OUTPUT: List of user profiles
        // ========================================================================
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var users = await _userRepo.GetAllUsers();
            return Ok(users);
        }

        // ========================================================================
        // 📌 ENDPOINT 3: Get 1 user by ID
        // 🔗 ROUTE: GET /api/user/{id}
        // 📥 INPUT: id (user_id)
        // 💾 DATABASE: SELECT FROM User WHERE user_id = @id
        // 📤 OUTPUT: User profile or 404
        // ========================================================================
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var user = await _userRepo.GetUserById(id);
            if (user == null)
            {
                return NotFound(new { message = $"User with ID {id} not found" });
            }
            return Ok(new
            {
                userId = (int)user.user_id,
                userName = (string)user.user_name,
                userEmail = (string)user.user_email,
                role = (string)user.role,
                gender = (string?)user.gender,
                contactNo = (string?)user.contact_no,
                userImage = (string?)user.user_image,
                alertRadiusMeters = user.alert_radius_meters != null ? (int)user.alert_radius_meters : 200
            });
        }

        // ========================================================================
        // 📌 ENDPOINT 4: Update basic user fields
        // 🔗 ROUTE: PUT /api/user/{id}
        // 📥 INPUT: id, userName, gender, contactNo, userImage
        // 💾 DATABASE: UPDATE User table
        // 📤 OUTPUT: Success message
        // ========================================================================
        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, string userName, string? gender = null, string? contactNo = null, string? userImage = null)
        {
            var rows = await _userRepo.UpdateUser(id, userName, null, null, gender, contactNo, userImage);
            if (rows == 0)
            {
                return NotFound(new { message = $"User with ID {id} not found" });
            }
            return Ok(new { message = "User updated successfully" });
        }

        // ========================================================================
        // 📌 ENDPOINT 5: Update full profile (User + Address + Provider info)
        // 🔗 ROUTE: PUT /api/user/{id}/profile
        // 📥 INPUT: id, name, email, password, gender, contactNo, address details, GPS coordinates
        // 💾 DATABASE: 
        //    1. Updates User table
        //    2. Upserts Address table
        //    3. Updates ServiceProvider table (if provider)
        // 📤 OUTPUT: Updated profile object
        // ========================================================================
        [HttpPut("{id}/profile")]
        public async Task<IActionResult> UpdateFullProfile(
            int id,
            string userName,
            string? userEmail = null,
            string? userPassword = null,
            string? gender = null,
            string? contactNo = null,
            string? country = null,
            string? province = null,
            string? city = null,
            string? area = null,
            string? addressLine = null,
            decimal? latitude = null,
            decimal? longitude = null,
            int? serviceId = null,
            int? serviceRadiusKm = null,
            [FromServices] AddressRepository? addressRepo = null,
            [FromServices] ServiceProviderRepository? providerRepo = null)
        {
            // 1. Update User table
            await _userRepo.UpdateUser(id, userName, userEmail, userPassword, gender, contactNo);

            // 2. Update Address if coordinates or addressLine/area are provided
            if (addressRepo != null && (latitude.HasValue || !string.IsNullOrWhiteSpace(area) || !string.IsNullOrWhiteSpace(addressLine)))
            {
                decimal lat = latitude ?? 33.65411671m;
                decimal lng = longitude ?? 73.08904356m;
                await addressRepo.UpsertUserAddress(
                    id,
                    lat,
                    lng,
                    country ?? "Pakistan",
                    province ?? "Punjab",
                    city ?? "Islamabad",
                    area ?? "Islamabad",
                    "Home",
                    addressLine ?? area
                );
            }

            // 3. Update ServiceProvider if serviceId or serviceRadiusKm provided
            if (providerRepo != null && (serviceId.HasValue || serviceRadiusKm.HasValue))
            {
                int radius = serviceRadiusKm ?? 5;
                int sId = serviceId ?? 1;
                await providerRepo.Update(id, radius, sId);
            }

            var updatedUser = await _userRepo.GetUserById(id);
            var updatedAddresses = addressRepo != null ? await addressRepo.GetByUserId(id) : null;
            var primaryAddress = updatedAddresses != null ? ((IEnumerable<dynamic>)updatedAddresses).FirstOrDefault() : null;

            object? userObj = null;
            if (updatedUser != null)
            {
                userObj = new
                {
                    userId = (int)updatedUser.user_id,
                    userName = (string)updatedUser.user_name,
                    userEmail = (string)updatedUser.user_email,
                    role = (string)updatedUser.role,
                    gender = (string?)updatedUser.gender,
                    contactNo = (string?)updatedUser.contact_no,
                    userImage = (string?)updatedUser.user_image,
                    alertRadiusMeters = updatedUser.alert_radius_meters != null ? (int)updatedUser.alert_radius_meters : 200
                };
            }

            object? addressObj = null;
            if (primaryAddress != null)
            {
                addressObj = new
                {
                    addressId = (int)primaryAddress.AddressId,
                    userId = (int)primaryAddress.UserId,
                    latitude = (decimal)primaryAddress.Latitude,
                    longitude = (decimal)primaryAddress.Longitude,
                    country = (string?)primaryAddress.Country,
                    province = (string?)primaryAddress.Province,
                    city = (string?)primaryAddress.City,
                    area = (string?)primaryAddress.Area,
                    locationType = (string?)primaryAddress.LocationType,
                    addressLine = (string?)primaryAddress.AddressLine,
                    createdAt = primaryAddress.CreatedAt != null ? primaryAddress.CreatedAt.ToString() : null
                };
            }

            return Ok(new
            {
                message = "Profile updated successfully!",
                user = userObj,
                address = addressObj
            });
        }

        // ========================================================================
        // 📌 ENDPOINT 6: Delete user
        // 🔗 ROUTE: DELETE /api/user/{id}
        // 📥 INPUT: id
        // 💾 DATABASE: DELETE FROM User WHERE user_id = @id
        // 📤 OUTPUT: Success message
        // ========================================================================
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var rows = await _userRepo.DeleteUser(id);
            if (rows == 0)
            {
                return NotFound(new { message = $"User with ID {id} not found" });
            }
            return Ok(new { message = "User deleted successfully" });
        }

        // ========================================================================
        // 📌 ENDPOINT 7: Update resident proximity alert radius
        // 🔗 ROUTE: PUT /api/user/{id}/radius?meters=200
        // 📥 INPUT: id, meters
        // 💾 DATABASE: UPDATE User SET alert_radius_meters = @meters
        // 📤 OUTPUT: Success message and new radius
        // ========================================================================
        [HttpPut("{id}/radius")]
        public async Task<IActionResult> UpdateRadius(int id, int meters)
        {
            await _userRepo.UpdateAlertRadius(id, meters);
            return Ok(new { message = "Alert radius updated successfully", radiusMeters = meters });
        }
    }
}
