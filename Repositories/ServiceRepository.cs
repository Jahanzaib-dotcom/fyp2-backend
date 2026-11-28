using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    // ============================================================================
    // 🛠️ SERVICE REPOSITORY
    // Manages community service categories (Milk Delivery, Garbage, Newspaper)
    // ============================================================================
    public class ServiceRepository
    {
        private readonly SqlConnectionFactory _db;

        public ServiceRepository(SqlConnectionFactory db)
        {
            _db = db;
        }

        // ========================================================================
        // 📌 FUNCTION 1: Add a new service
        // 📥 INPUT: service name (e.g. "Milk Delivery")
        // 💾 DATABASE: INSERT into Service table
        // 📤 OUTPUT: The newly generated service_id
        // ========================================================================
        public async Task<int> Create(string service)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                INSERT INTO Service (service) VALUES (@service);
                SELECT LAST_INSERT_ID();
            ";
            return await conn.ExecuteScalarAsync<int>(query, new { service });
        }

        // ========================================================================
        // 📌 FUNCTION 2: Get all services
        // 📥 INPUT: None
        // 💾 DATABASE: SELECT * FROM Service
        // 📤 OUTPUT: List of services sorted by name
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetAll()
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = "SELECT service_id AS ServiceId, service AS Service FROM Service ORDER BY service ASC;";
            return await conn.QueryAsync(query);
        }

        // ========================================================================
        // 📌 FUNCTION 3: Get 1 service by its ID
        // 📥 INPUT: id (service_id)
        // 💾 DATABASE: SELECT FROM Service WHERE service_id = @id
        // 📤 OUTPUT: Single service object or null
        // ========================================================================
        public async Task<dynamic?> GetById(int id)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = "SELECT service_id AS ServiceId, service AS Service FROM Service WHERE service_id = @id;";
            return await conn.QueryFirstOrDefaultAsync(query, new { id });
        }

        // ========================================================================
        // 📌 FUNCTION 4: Update a service name
        // 📥 INPUT: id, service name
        // 💾 DATABASE: UPDATE Service SET service = @service WHERE service_id = @id
        // 📤 OUTPUT: Rows affected (1)
        // ========================================================================
        public async Task<int> Update(int id, string service)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = "UPDATE Service SET service = @service WHERE service_id = @id;";
            return await conn.ExecuteAsync(query, new { id, service });
        }

        // ========================================================================
        // 📌 FUNCTION 5: Delete a service
        // 📥 INPUT: id
        // 💾 DATABASE: DELETE FROM Service WHERE service_id = @id
        // 📤 OUTPUT: Rows affected (1)
        // ========================================================================
        public async Task<int> Delete(int id)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = "DELETE FROM Service WHERE service_id = @id;";
            return await conn.ExecuteAsync(query, new { id });
        }
    }
}
