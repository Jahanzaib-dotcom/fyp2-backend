// ==============================================================================
// SqlConnectionFactory.cs
// DailyVisitor Backend - Database Connection Factory
//
// PURPOSE:
// Provides openable IDbConnection instances (MySqlConnection) for Dapper.
//
// HOW IT WORKS:
// 1. Reads the "DefaultConnection" connection string from appsettings.json.
// 2. Creates and returns a new MySqlConnection whenever a controller or repository
//    needs to execute a SQL query or transaction.
// 3. Registered as a Singleton in Program.cs:
//    builder.Services.AddSingleton<SqlConnectionFactory>();
// ==============================================================================

using MySql.Data.MySqlClient;
using System.Data;

namespace fyp2.Data
{
    public class SqlConnectionFactory
    {
        private readonly string _connectionString;

        public SqlConnectionFactory(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")!;
        }

        public IDbConnection CreateConnection()
        {
            return new MySqlConnection(_connectionString);
        }
    }
}
