using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    // ============================================================================
    // 👤 USER REPOSITORY
    // Manages user accounts (Residents and Service Providers / Visitors)
    // ============================================================================
    public class UserRepository
    {
        private readonly SqlConnectionFactory _db;

        public UserRepository(SqlConnectionFactory db)
        {
            _db = db;
        }

        // ========================================================================
        // 📌 FUNCTION 1: Create a new user account
        // 📥 INPUT: userName, userEmail, userPassword, role ('RESIDENT'/'PROVIDER'), contactNo
        // 💾 DATABASE: INSERT into User table
        // 📤 OUTPUT: The newly generated user_id
        // ========================================================================
        public async Task<int> CreateUser(string userName, string userEmail, string userPassword, string role, string? gender = null, string? contactNo = null, string? userImage = null)
        {
            using IDbConnection conn = _db.CreateConnection();

            string query = @"
                INSERT INTO `User` 
                (user_name, user_email, user_password, gender, contact_no, role, user_image)
                VALUES
                (@userName, @userEmail, @userPassword, @gender, @contactNo, @role, @userImage);

                SELECT LAST_INSERT_ID();
            ";

            return await conn.ExecuteScalarAsync<int>(query, new { userName, userEmail, userPassword, gender, contactNo, role, userImage });
        }

        // ========================================================================
        // 📌 FUNCTION 2: Get all users
        // 📥 INPUT: None
        // 💾 DATABASE: SELECT from User (excluding raw password)
        // 📤 OUTPUT: List of user profiles
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetAllUsers()
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                SELECT user_id, user_name, user_email, gender, contact_no, role, user_image, alert_radius_meters, created_at 
                FROM `User`
                ORDER BY user_id ASC;
            ";
            return await conn.QueryAsync(query);
        }

        // ========================================================================
        // 📌 FUNCTION 3: Get 1 user by ID
        // 📥 INPUT: id (user_id)
        // 💾 DATABASE: SELECT from User WHERE user_id = @id
        // 📤 OUTPUT: User profile or null
        // ========================================================================
        public async Task<dynamic?> GetUserById(int id)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                SELECT user_id, user_name, user_email, gender, contact_no, role, user_image, alert_radius_meters, created_at 
                FROM `User` 
                WHERE user_id = @id;
            ";
            return await conn.QueryFirstOrDefaultAsync(query, new { id });
        }

        // ========================================================================
        // 📌 FUNCTION 4: Find user by email address
        // 📥 INPUT: email
        // 💾 DATABASE: SELECT from User WHERE user_email = @email
        // 📤 OUTPUT: User record or null
        // ========================================================================
        public async Task<dynamic?> GetUserByEmail(string email)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = "SELECT * FROM `User` WHERE user_email = @email LIMIT 1;";
            return await conn.QueryFirstOrDefaultAsync(query, new { email });
        }

        // ========================================================================
        // 📌 FUNCTION 5: Update user profile fields
        // 📥 INPUT: id, userName, userEmail, userPassword, gender, contactNo, userImage
        // 💾 DATABASE: UPDATE User table
        // 📤 OUTPUT: Rows affected (1)
        // ========================================================================
        public async Task<int> UpdateUser(int id, string userName, string? userEmail = null, string? userPassword = null, string? gender = null, string? contactNo = null, string? userImage = null)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                UPDATE `User`
                SET user_name = @userName,
                    user_email = COALESCE(@userEmail, user_email),
                    user_password = IF(@userPassword IS NOT NULL AND @userPassword != '', @userPassword, user_password),
                    gender = COALESCE(@gender, gender),
                    contact_no = COALESCE(@contactNo, contact_no),
                    user_image = COALESCE(@userImage, user_image)
                WHERE user_id = @id;
            ";

            return await conn.ExecuteAsync(query, new { id, userName, userEmail, userPassword, gender, contactNo, userImage });
        }

        // ========================================================================
        // 📌 FUNCTION 6: Update proximity alert radius in meters for resident
        // 📥 INPUT: id, radiusMeters (e.g. 100, 200, 500)
        // 💾 DATABASE: UPDATE User SET alert_radius_meters = @radiusMeters
        // 📤 OUTPUT: Rows affected (1)
        // ========================================================================
        public async Task<int> UpdateAlertRadius(int id, int radiusMeters)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = "UPDATE `User` SET alert_radius_meters = @radiusMeters WHERE user_id = @id;";
            return await conn.ExecuteAsync(query, new { id, radiusMeters });
        }

        // ========================================================================
        // 📌 FUNCTION 7: Delete a user
        // 📥 INPUT: id
        // 💾 DATABASE: DELETE FROM User WHERE user_id = @id
        // 📤 OUTPUT: Rows affected (1)
        // ========================================================================
        public async Task<int> DeleteUser(int id)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = "DELETE FROM `User` WHERE user_id = @id;";
            return await conn.ExecuteAsync(query, new { id });
        }

        // ========================================================================
        // 📌 FUNCTION 8: Verify user login credentials
        // 📥 INPUT: email, password
        // 💾 DATABASE: SELECT from User matching email & password
        // 📤 OUTPUT: User profile if credentials match, else null
        // ========================================================================
        public async Task<dynamic?> Login(string email, string password)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                SELECT user_id, user_name, user_email, role, contact_no, user_image, gender, alert_radius_meters 
                FROM `User` 
                WHERE user_email = @email 
                  AND user_password = @password;
            ";
            return await conn.QueryFirstOrDefaultAsync(query, new { email, password });
        }
    }
}
