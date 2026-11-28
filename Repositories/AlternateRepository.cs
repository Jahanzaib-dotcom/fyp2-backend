using Dapper;
using fyp2.Data;
using System.Data;

namespace fyp2.Repositories
{
    // ============================================================================
    // 👥 ALTERNATE REPOSITORY
    // Manages:
    // 1. Resident Neighbours & Family (who receive milk/news when resident is away)
    // 2. Visitor Backup Colleagues (who cover routes when provider is sick)
    // ============================================================================
    public class AlternateRepository
    {
        private readonly SqlConnectionFactory _db;

        public AlternateRepository(SqlConnectionFactory db)
        {
            _db = db;
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Adds a new alternate (neighbour or colleague).
        // 📥 INPUTS / PARAMETERS:
        //    - userId: The resident or provider adding the alternate.
        //    - userRole: 'RESIDENT' or 'PROVIDER'.
        //    - name: Name of the alternate (e.g. "Ahmad Raza").
        //    - phone: Contact number (e.g. "0300-1234567").
        //    - address: Delivery address.
        //    - locationNote: e.g. "Next door (right)".
        //    - alternateType: 'NEIGHBOUR', 'FAMILY', 'COLLEAGUE', 'BACKUP'.
        // 💾 WHAT IT SAVES: Inserts a new row into the Alternate table.
        // 📤 WHAT IT RETURNS: The newly generated alternate_id.
        // ========================================================================
        public async Task<int> Create(int userId, string userRole, string name, string phone, string? address, string? locationNote, string alternateType)
        {
            using IDbConnection conn = _db.CreateConnection();

            string checkSql = "SELECT alternate_id FROM Alternate WHERE user_id = @userId AND LOWER(name) = LOWER(@name) LIMIT 1;";
            var existingId = await conn.QueryFirstOrDefaultAsync<int?>(checkSql, new { userId, name });
            if (existingId.HasValue && existingId.Value > 0)
            {
                string updateSql = @"
                    UPDATE Alternate 
                    SET phone = @phone, address = @address, location_note = @locationNote, alternate_type = @alternateType, status = 'ACTIVE'
                    WHERE alternate_id = @altId;
                ";
                await conn.ExecuteAsync(updateSql, new { phone, address, locationNote, alternateType, altId = existingId.Value });
                return existingId.Value;
            }

            string sql = @"
                INSERT INTO Alternate (user_id, user_role, name, phone, address, location_note, alternate_type, status)
                VALUES (@userId, @userRole, @name, @phone, @address, @locationNote, @alternateType, 'ACTIVE');
                SELECT LAST_INSERT_ID();
            ";

            return await conn.ExecuteScalarAsync<int>(sql, new { userId, userRole, name, phone, address, locationNote, alternateType });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Gets all alternates added by a user.
        // 📥 INPUTS / PARAMETERS:
        //    - userId: The ID of the resident or provider.
        // 💾 WHAT IT SAVES: Nothing (Read-only query).
        // 📤 WHAT IT RETURNS: List of neighbours or backup colleagues for this user.
        // ========================================================================
        public async Task<IEnumerable<dynamic>> GetByUser(int userId)
        {
            using IDbConnection conn = _db.CreateConnection();

            // Simple basic SELECT query
            string sql = @"
                SELECT alternate_id AS AlternateId, 
                       user_id AS UserId, 
                       user_role AS UserRole,
                       name AS Name, 
                       phone AS Phone, 
                       address AS Address, 
                       location_note AS LocationNote,
                       alternate_type AS AlternateType, 
                       status AS Status, 
                       created_at AS CreatedAt
                FROM Alternate
                WHERE user_id = @userId
                ORDER BY alternate_id DESC;
            ";

            return await conn.QueryAsync(sql, new { userId });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Deletes an alternate from the user's list.
        // 📥 INPUTS / PARAMETERS:
        //    - alternateId: ID of alternate to remove.
        //    - userId: ID of the user who owns it (security check).
        // 💾 WHAT IT SAVES: Deletes the row from Alternate table.
        // 📤 WHAT IT RETURNS: Number of rows deleted (1).
        // ========================================================================
        public async Task<int> Delete(int alternateId, int userId)
        {
            using IDbConnection conn = _db.CreateConnection();
            string sql = "DELETE FROM Alternate WHERE alternate_id = @alternateId AND user_id = @userId;";
            return await conn.ExecuteAsync(sql, new { alternateId, userId });
        }

        // ========================================================================
        // 📌 WHAT THIS FUNCTION DOES: Updates status of an alternate (e.g. ACTIVE or PENDING).
        // 📥 INPUTS / PARAMETERS:
        //    - alternateId: ID of alternate to update.
        //    - status: 'ACTIVE' or 'PENDING'.
        // 💾 WHAT IT SAVES: Updates status column in Alternate table.
        // 📤 WHAT IT RETURNS: Number of rows updated (1).
        // ========================================================================
        public async Task<int> UpdateStatus(int alternateId, string status)
        {
            using IDbConnection conn = _db.CreateConnection();
            string sql = "UPDATE Alternate SET status = @status WHERE alternate_id = @alternateId;";
            return await conn.ExecuteAsync(sql, new { alternateId, status });
        }

        // ========================================================================
        // 📌 FUNCTION: Accept neighbour/alternate request mutually
        // 📥 INPUTS: userId (accepter), requesterName, notificationId
        // 💾 DATABASE: 
        //    1. Inserts requester into accepter's Alternate table
        //    2. Inserts accepter into requester's Alternate table
        //    3. Deletes notification for accepter
        //    4. Sends informational confirmation to requester (NO 'Request' in title)
        // 📤 OUTPUT: (bool success, string message, dynamic neighbour)
        // ========================================================================
        public async Task<(bool success, string message, dynamic? neighbour)> AcceptNeighbourRequest(int userId, string requesterName, int notificationId = 0)
        {
            using IDbConnection conn = _db.CreateConnection();

            // 1. Resolve accepter user
            var accepter = await conn.QueryFirstOrDefaultAsync<dynamic>(
                @"SELECT u.user_id, u.user_name, u.contact_no, u.role, a.area, a.address_line 
                  FROM `User` u 
                  LEFT JOIN Address a ON u.user_id = a.user_id 
                  WHERE u.user_id = @userId 
                  ORDER BY a.address_id DESC LIMIT 1;",
                new { userId }
            );

            if (accepter == null)
            {
                return (false, "Accepter user not found", null);
            }

            // 2. Resolve requester user
            var requester = await conn.QueryFirstOrDefaultAsync<dynamic>(
                @"SELECT u.user_id, u.user_name, u.contact_no, u.role, a.area, a.address_line 
                  FROM `User` u 
                  LEFT JOIN Address a ON u.user_id = a.user_id 
                  WHERE LOWER(TRIM(u.user_name)) = LOWER(TRIM(@requesterName)) 
                  ORDER BY a.address_id DESC LIMIT 1;",
                new { requesterName }
            );

            if (requester == null)
            {
                return (false, "Requester user not found", null);
            }

            int reqUserId = (int)requester.user_id;
            string accName = (string)(accepter.user_name ?? "Resident");
            string accPhone = (string)(accepter.contact_no ?? "0300-0000000");
            string accAddress = (string)(accepter.area ?? accepter.address_line ?? "Same Sector");
            string accRole = (string)(accepter.role ?? "RESIDENT");

            string reqName = (string)(requester.user_name ?? requesterName);
            string reqPhone = (string)(requester.contact_no ?? "0300-0000000");
            string reqAddress = (string)(requester.area ?? requester.address_line ?? "Same Sector");
            string reqRole = (string)(requester.role ?? "RESIDENT");

            // 3. Add requester as alternate for accepter (user_id = userId)
            var existingForAccepter = await conn.QueryFirstOrDefaultAsync<int?>(
                "SELECT alternate_id FROM Alternate WHERE user_id = @userId AND LOWER(TRIM(name)) = LOWER(TRIM(@reqName)) LIMIT 1;",
                new { userId, reqName }
            );

            int accepterAltId;
            if (existingForAccepter.HasValue)
            {
                accepterAltId = existingForAccepter.Value;
                await conn.ExecuteAsync(
                    "UPDATE Alternate SET status = 'ACTIVE', phone = @reqPhone, address = @reqAddress WHERE alternate_id = @accepterAltId;",
                    new { accepterAltId, reqPhone, reqAddress }
                );
            }
            else
            {
                accepterAltId = await conn.ExecuteScalarAsync<int>(
                    @"INSERT INTO Alternate (user_id, user_role, name, phone, address, location_note, alternate_type, status)
                      VALUES (@userId, @accRole, @reqName, @reqPhone, @reqAddress, 'Neighbour', 'NEIGHBOUR', 'ACTIVE');
                      SELECT LAST_INSERT_ID();",
                    new { userId, accRole, reqName, reqPhone, reqAddress }
                );
            }

            // 4. Add accepter as alternate for requester (user_id = reqUserId)
            var existingForRequester = await conn.QueryFirstOrDefaultAsync<int?>(
                "SELECT alternate_id FROM Alternate WHERE user_id = @reqUserId AND LOWER(TRIM(name)) = LOWER(TRIM(@accName)) LIMIT 1;",
                new { reqUserId, accName }
            );

            if (existingForRequester.HasValue)
            {
                await conn.ExecuteAsync(
                    "UPDATE Alternate SET status = 'ACTIVE', phone = @accPhone, address = @accAddress WHERE alternate_id = @altId;",
                    new { altId = existingForRequester.Value, accPhone, accAddress }
                );
            }
            else
            {
                await conn.ExecuteAsync(
                    @"INSERT INTO Alternate (user_id, user_role, name, phone, address, location_note, alternate_type, status)
                      VALUES (@reqUserId, @reqRole, @accName, @accPhone, @accAddress, 'Neighbour', 'NEIGHBOUR', 'ACTIVE');",
                    new { reqUserId, reqRole, accName, accPhone, accAddress }
                );
            }

            // 5. Clean up the notification for accepter
            if (notificationId > 0)
            {
                await conn.ExecuteAsync("DELETE FROM Notification WHERE notification_id = @notificationId AND user_id = @userId;", new { notificationId, userId });
            }
            await conn.ExecuteAsync(
                @"DELETE FROM Notification 
                  WHERE user_id = @userId 
                    AND type = 'ALTERNATE' 
                    AND (title LIKE '%Request%' OR message LIKE CONCAT('%', @reqName, '%'));",
                new { userId, reqName }
            );

            // 6. Send a CONFIRMATION notification to the requester (Title WITHOUT 'Request'!)
            await conn.ExecuteAsync(
                @"INSERT INTO Notification (user_id, title, message, type, is_read)
                  VALUES (@reqUserId, 'Alternate Connected! 🤝', CONCAT(@accName, ' accepted your alternate request. You are now trusted neighbours!'), 'ALTERNATE', 0);",
                new { reqUserId, accName }
            );

            return (true, "Alternate accepted and mutual connection established.", new
            {
                alternateId = accepterAltId,
                name = reqName,
                phone = reqPhone,
                address = reqAddress
            });
        }

        public async Task<bool> RejectNeighbourRequest(int userId, string requesterName, int notificationId = 0)
        {
            using IDbConnection conn = _db.CreateConnection();

            var requester = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT user_id FROM `User` WHERE LOWER(TRIM(user_name)) = LOWER(TRIM(@requesterName)) LIMIT 1;",
                new { requesterName }
            );

            var accepter = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "SELECT user_name FROM `User` WHERE user_id = @userId LIMIT 1;",
                new { userId }
            );

            string myName = accepter != null ? (string)(accepter.user_name ?? "Resident") : "Resident";

            if (notificationId > 0)
            {
                await conn.ExecuteAsync("DELETE FROM Notification WHERE notification_id = @notificationId AND user_id = @userId;", new { notificationId, userId });
            }
            await conn.ExecuteAsync(
                @"DELETE FROM Notification 
                  WHERE user_id = @userId 
                    AND type = 'ALTERNATE' 
                    AND (title LIKE '%Request%' OR message LIKE CONCAT('%', @requesterName, '%'));",
                new { userId, requesterName }
            );

            if (requester != null)
            {
                int reqUserId = (int)requester.user_id;
                await conn.ExecuteAsync(
                    @"INSERT INTO Notification (user_id, title, message, type, is_read)
                      VALUES (@reqUserId, 'Alternate Request Declined ⚠️', CONCAT(@myName, ' declined your alternate request.'), 'ALTERNATE', 0);",
                    new { reqUserId, myName }
                );
            }

            return true;
        }
    }
}
