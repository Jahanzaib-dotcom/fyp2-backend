using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    // ============================================================================
    // ⏰ SHIFT REPOSITORY
    // Manages working hours and delivery shifts for service providers
    // ============================================================================
    public class ShiftRepository
    {
        private readonly SqlConnectionFactory _db;

        public ShiftRepository(SqlConnectionFactory db)
        {
            _db = db;
        }

        // ========================================================================
        // 📌 FUNCTION 1: Create a new delivery shift
        // 📥 INPUT: providerId, startTime, endTime, days (e.g. Mon,Tue), label (e.g. Morning)
        // 💾 DATABASE: INSERT into Shift table
        // 📤 OUTPUT: The newly generated shift_id
        // ========================================================================
        public async Task<int> Create(int providerId, TimeSpan startTime, TimeSpan endTime, string days, string? label = null)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                INSERT INTO Shift (provider_id, start_time, end_time, days, label)
                VALUES (@providerId, @startTime, @endTime, @days, @label);
                SELECT LAST_INSERT_ID();
            ";
            return await conn.ExecuteScalarAsync<int>(query, new { providerId, startTime, endTime, days, label });
        }

        // ========================================================================
        // 📌 FUNCTION 2: Get all shifts in the system
        // 📥 INPUT: None
        // 💾 DATABASE: SELECT * FROM Shift
        // 📤 OUTPUT: List of all shifts
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetAll()
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                SELECT shift_id AS ShiftId,
                       provider_id AS ProviderId,
                       start_time AS StartTime,
                       end_time AS EndTime,
                       days AS Days,
                       label AS Label
                FROM Shift;
            ";
            return await conn.QueryAsync(query);
        }

        // ========================================================================
        // 📌 FUNCTION 3: Get 1 shift by its ID
        // 📥 INPUT: shiftId
        // 💾 DATABASE: SELECT FROM Shift WHERE shift_id = @shiftId
        // 📤 OUTPUT: Single shift object
        // ========================================================================
        public async Task<dynamic?> GetById(int shiftId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                SELECT shift_id AS ShiftId,
                       provider_id AS ProviderId,
                       start_time AS StartTime,
                       end_time AS EndTime,
                       days AS Days,
                       label AS Label
                FROM Shift
                WHERE shift_id = @shiftId;
            ";
            return await conn.QueryFirstOrDefaultAsync(query, new { shiftId });
        }

        // ========================================================================
        // 📌 FUNCTION 4: Get all shifts for a specific provider
        // 📥 INPUT: providerId (e.g. 1)
        // 💾 DATABASE: SELECT FROM Shift WHERE provider_id = @providerId
        // 📤 OUTPUT: List of working shifts for that provider
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetByProviderId(int providerId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                SELECT shift_id AS ShiftId,
                       provider_id AS ProviderId,
                       start_time AS StartTime,
                       end_time AS EndTime,
                       days AS Days,
                       label AS Label
                FROM Shift
                WHERE provider_id = @providerId;
            ";
            return await conn.QueryAsync(query, new { providerId });
        }

        // ========================================================================
        // 📌 FUNCTION 5: Update an existing shift
        // 📥 INPUT: shiftId, providerId, startTime, endTime, days, label
        // 💾 DATABASE: UPDATE Shift
        // 📤 OUTPUT: Rows affected (1)
        // ========================================================================
        public async Task<int> Update(int shiftId, int providerId, TimeSpan startTime, TimeSpan endTime, string days, string? label = null)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = @"
                UPDATE Shift
                SET provider_id = @providerId,
                    start_time = @startTime,
                    end_time = @endTime,
                    days = @days,
                    label = @label
                WHERE shift_id = @shiftId;
            ";
            return await conn.ExecuteAsync(query, new { shiftId, providerId, startTime, endTime, days, label });
        }

        // ========================================================================
        // 📌 FUNCTION 6: Delete a shift
        // 📥 INPUT: shiftId
        // 💾 DATABASE: DELETE FROM Shift WHERE shift_id = @shiftId
        // 📤 OUTPUT: Rows affected (1)
        // ========================================================================
        public async Task<int> Delete(int shiftId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string query = "DELETE FROM Shift WHERE shift_id = @shiftId;";
            return await conn.ExecuteAsync(query, new { shiftId });
        }
    }
}
