using MySqlConnector;
using Microsoft.AspNetCore.Identity;
using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

namespace TickITTest.Utils
{
    public class DatabaseHelper
    {
        private readonly string _connectionString = LoadConnectionString();

        public async Task<MySqlConnection> OpenConnectionAsync()
        {
            if (string.IsNullOrWhiteSpace(_connectionString))
                throw new InvalidOperationException(
                    "TICKIT_TEST_DB_CONNECTION is not configured and TickIT/appsettings.json could not be used.");

            var connection = new MySqlConnection(_connectionString);
            await connection.OpenAsync();
            return connection;
        }

        public async Task EnsureTestAccountsAsync()
        {
            var passwordHasher = new PasswordHasher<object>();
            await EnsureUserAsync("Test", "Admin", "admin@tickit.com", "Admin@12345", "Admin", passwordHasher);
            await EnsureUserAsync("Test", "Employee", "employee@test.com", "Employee123!", "user", passwordHasher);
            await EnsureUserAsync("Test", "Inactive", "inactive@test.com", "Inactive123!", "user", passwordHasher, "inactive");
            var technicianId = await EnsureUserAsync("Test", "Technician", "technician@test.com", "Tech123!", "Technician", passwordHasher);

            var technicianExists = await ExecuteScalarAsync(
                "SELECT TechnicianID FROM Technicians WHERE UserID=@userId LIMIT 1",
                P("@userId", technicianId));

            if (technicianExists is null)
            {
                await ExecuteAsync(
                    "INSERT INTO Technicians (UserID, Specialization, Availability) VALUES (@userId, 'Technical Support', 'Available')",
                    P("@userId", technicianId));
            }
        }

        private async Task<int> EnsureUserAsync(
            string firstName,
            string lastName,
            string email,
            string password,
            string role,
            PasswordHasher<object> passwordHasher,
            string accountStatus = "active")
        {
            var existing = await ExecuteScalarAsync(
                "SELECT UserID FROM Users WHERE Email=@email LIMIT 1",
                P("@email", email));

            if (existing is not null)
            {
                // Reset our own @test.com accounts so leftover data cannot break logins.
                if (email.EndsWith("@test.com"))
                {
                    await ExecuteAsync(
                        "UPDATE Users SET PasswordHash=@passwordHash, Role=@role, AccountStatus=@status WHERE Email=@email",
                        P("@passwordHash", passwordHasher.HashPassword(new object(), password)),
                        P("@role", role),
                        P("@status", accountStatus),
                        P("@email", email));
                }

                return Convert.ToInt32(existing);
            }

            var passwordHash = passwordHasher.HashPassword(new object(), password);
            await ExecuteAsync(
                "INSERT INTO Users (FirstName, LastName, Email, PasswordHash, ContactNumber, Department, Role, AccountStatus) " +
                "VALUES (@firstName, @lastName, @email, @passwordHash, '09123456789', 'IT Department', @role, @status)",
                P("@firstName", firstName),
                P("@lastName", lastName),
                P("@email", email),
                P("@passwordHash", passwordHash),
                P("@role", role),
                P("@status", accountStatus));

            return Convert.ToInt32(await ExecuteScalarAsync("SELECT UserID FROM Users WHERE Email=@email LIMIT 1", P("@email", email)));
        }

        public async Task<object?> ExecuteScalarAsync(
            string sql, params MySqlParameter[] parameters)
        {
            await using var connection = await OpenConnectionAsync();
            await using var command = new MySqlCommand(NormalizeTableNames(sql), connection);
            command.Parameters.AddRange(parameters);
            return await command.ExecuteScalarAsync();
        }

        public async Task<int> ExecuteAsync(
            string sql, params MySqlParameter[] parameters)
        {
            await using var connection = await OpenConnectionAsync();
            await using var command = new MySqlCommand(NormalizeTableNames(sql), connection);
            command.Parameters.AddRange(parameters);
            return await command.ExecuteNonQueryAsync();
        }

        public static MySqlParameter P(string name, object? value)
        {
            return new MySqlParameter(name, value ?? DBNull.Value);
        }

        private static string LoadConnectionString()
        {
            var environmentConnection = Environment.GetEnvironmentVariable("TICKIT_TEST_DB_CONNECTION");
            if (!string.IsNullOrWhiteSpace(environmentConnection))
                return environmentConnection;

            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null)
            {
                var settingsPath = Path.Combine(directory.FullName, "TickIT", "appsettings.json");
                if (File.Exists(settingsPath))
                {
                    using var document = JsonDocument.Parse(File.ReadAllText(settingsPath));
                    if (document.RootElement.TryGetProperty("ConnectionStrings", out var connectionStrings) &&
                        connectionStrings.TryGetProperty("DefaultConnection", out var defaultConnection))
                    {
                        return defaultConnection.GetString() ?? "";
                    }
                }

                directory = directory.Parent;
            }

            return "";
        }

        private static string NormalizeTableNames(string sql)
        {
            return sql
                .Replace("ticketstatushistory", "TicketStatusHistories", StringComparison.OrdinalIgnoreCase)
                .Replace("ticketupdates", "TicketUpdates", StringComparison.OrdinalIgnoreCase)
                .Replace("supporttickets", "SupportTickets", StringComparison.OrdinalIgnoreCase)
                .Replace("ticketcategories", "TicketCategories", StringComparison.OrdinalIgnoreCase)
                .Replace("technicians", "Technicians", StringComparison.OrdinalIgnoreCase)
                .Replace("users", "Users", StringComparison.OrdinalIgnoreCase);
        }
    }
}