using Microsoft.AspNetCore.Mvc;
using fyp2.Repositories;
using System.Text.Json;

namespace fyp2.Controllers
{
    // ============================================================================
    // 🔐 AUTH CONTROLLER (/api/auth)
    // Manages user registration, sign in, role detection, and session initialization
    // ============================================================================
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly UserRepository _userRepo;
        private readonly AddressRepository _addressRepo;
        private readonly ServiceProviderRepository _providerRepo;
        private readonly ServiceRepository _serviceRepo;

        public AuthController(
            UserRepository userRepo,
            AddressRepository addressRepo,
            ServiceProviderRepository providerRepo,
            ServiceRepository serviceRepo)
        {
            _userRepo = userRepo;
            _addressRepo = addressRepo;
            _providerRepo = providerRepo;
            _serviceRepo = serviceRepo;
        }

        // ========================================================================
        // 📌 ENDPOINT 1: Register / Sign up a new Resident or Visitor
        // 🔗 ROUTES: POST /api/auth/register, POST /api/residents/signup, POST /api/visitors/signup
        // 📥 INPUT: JSON body with userName, userEmail, userPassword, role, contactNo, coordinates
        // 💾 DATABASE: 
        //      1. INSERT into User table
        //      2. If coordinates provided -> INSERT into Address table
        //      3. If role is PROVIDER -> INSERT into ServiceProvider table
        // 📤 OUTPUT: 200 OK with new userId, token, and user profile
        // ========================================================================
        [HttpPost("register")]
        [HttpPost("/api/residents/signup")]
        [HttpPost("/api/visitors/signup")]
        public async Task<IActionResult> Register([FromBody] JsonElement body)
        {
            // 1. Read input values safely
            string userName = GetString(body, "userName", "name", "fullName");
            string userEmail = GetString(body, "userEmail", "email");
            string userPassword = GetString(body, "userPassword", "password");
            string role = GetString(body, "role");
            if (string.IsNullOrWhiteSpace(role))
            {
                role = Request.Path.Value?.Contains("visitor") == true ? "PROVIDER" : "RESIDENT";
            }
            role = role.Trim().ToUpper();

            string contactNo = GetString(body, "contactNo", "phone");
            string gender = GetString(body, "gender");
            string userImage = GetString(body, "userImage");

            if (string.IsNullOrWhiteSpace(userEmail) || string.IsNullOrWhiteSpace(userPassword))
            {
                return BadRequest(new { message = "Email and password are required." });
            }

            // 2. Check if email already exists
            var existingUser = await _userRepo.GetUserByEmail(userEmail);
            if (existingUser != null)
            {
                return BadRequest(new { message = "Email already registered." });
            }

            // 3. Save user to database
            int userId = await _userRepo.CreateUser(userName, userEmail, userPassword, role, gender, contactNo, userImage);

            // 4. Save optional initial address if coordinates sent
            if (body.TryGetProperty("latitude", out var latProp) && body.TryGetProperty("longitude", out var lonProp))
            {
                decimal lat = latProp.GetDecimal();
                decimal lon = lonProp.GetDecimal();
                string country = GetString(body, "country");
                string province = GetString(body, "province");
                string city = GetString(body, "city");
                string area = GetString(body, "area");
                string addressLine = GetString(body, "addressLine", "address");
                await _addressRepo.Create(userId, lat, lon, country, province, city, area, "Home", addressLine);
            }

            // 5. If provider role, create initial ServiceProvider profile
            if (role == "PROVIDER")
            {
                int serviceId = 1;
                if (body.TryGetProperty("serviceId", out var sidProp))
                {
                    serviceId = sidProp.GetInt32();
                }
                int radius = 10;
                if (body.TryGetProperty("serviceRadiusKm", out var radProp))
                {
                    radius = radProp.GetInt32();
                }
                await _providerRepo.Create(userId, radius, serviceId);
            }

            // 6. Return response
            return Ok(new
            {
                message = "Account created successfully!",
                token = "session_active",
                userId,
                name = userName,
                email = userEmail,
                role
            });
        }

        // ========================================================================
        // 📌 ENDPOINT 2: User Login (Resident or Visitor)
        // 🔗 ROUTES: POST /api/auth/login, POST /api/residents/login, POST /api/visitors/login
        // 📥 INPUT: JSON body with email and password
        // 💾 DATABASE: SELECT from User WHERE user_email = @email AND user_password = @password
        // 📤 OUTPUT: 200 OK with user object, token, and role (or 401 Unauthorized)
        // ========================================================================
        [HttpPost("login")]
        [HttpPost("/api/residents/login")]
        [HttpPost("/api/visitors/login")]
        public async Task<IActionResult> Login([FromBody] JsonElement body)
        {
            string email = GetString(body, "email", "userEmail");
            string password = GetString(body, "password", "userPassword");

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                return BadRequest(new { message = "Please enter email and password" });
            }

            // Query database for matching user
            var user = await _userRepo.Login(email, password);
            if (user == null)
            {
                return Unauthorized(new { message = "Invalid email or password" });
            }

            int userId = (int)user.user_id;
            string userEmail = (string)user.user_email;
            string role = (string)user.role;
            string name = (string)user.user_name;
            int alertRadiusMeters = 200;
            try 
            {
                if (user.alert_radius_meters != null) 
                {
                    alertRadiusMeters = (int)user.alert_radius_meters;
                }
            } 
            catch { }

            return Ok(new
            {
                message = "Login successful",
                token = "session_active",
                userId,
                name,
                email = userEmail,
                role,
                alertRadiusMeters,
                user = new
                {
                    userId,
                    userName = name,
                    userEmail = userEmail,
                    role,
                    gender = user.gender,
                    contactNo = user.contact_no,
                    userImage = user.user_image,
                    alertRadiusMeters
                }
            });
        }

        // ========================================================================
        // 🛠️ HELPER FUNCTION: Read string parameter safely from JSON
        // ========================================================================
        private static string GetString(JsonElement body, params string[] names)
        {
            foreach (var n in names)
            {
                if (body.TryGetProperty(n, out var prop) && prop.ValueKind == JsonValueKind.String)
                {
                    return prop.GetString() ?? "";
                }
            }
            return "";
        }
    }
}
