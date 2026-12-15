
using Microsoft.Playwright;
using MySqlConnector;
using NUnit.Framework;
using TickITTest.Utils;
using System;
using System.Threading.Tasks;

namespace TickITTest.Test
{
    [TestFixture]
    [NonParallelizable]
    public class TechnicianTests : TestBase
    {
        private const string TechPassword = "Technician123!";

        private string email = "";
        private int techId;
        private int ticketId;

        [SetUp]
        public async Task Setup()
        {
            await LoginAsAdminAsync();

            Assert.That(Page.Url, Does.Contain("/Admin"));
        }

        private async Task<object?> QueryAsync(
            string sql, params MySqlParameter[] parameters)
        {
            return await GetValueAsync(sql, parameters);
        }

        private async Task<string?> UserAsync(string column)
        {
            return (await QueryAsync(
                $"SELECT {column} FROM users WHERE Email=@email",
                Param("@email", email)))?.ToString();
        }

        private async Task<string?> TechAsync(string column)
        {
            return (await QueryAsync(
                $@"SELECT t.{column} FROM technicians t
                   JOIN users u ON u.UserID=t.UserID
                   WHERE u.Email=@email",
                Param("@email", email)))?.ToString();
        }

        private async Task CreateTechAsync()
        {
            email = $"tech_{Guid.NewGuid():N}@test.com";

            await Page.GotoAsync($"{BaseUrl}/Admin/Technicians");

            await Page.Locator(
                "[data-bs-target='#addTechnicianModal']").ClickAsync();

            await Page.Locator("#employeeFirstName").FillAsync("Test");
            await Page.Locator("#employeeLastName").FillAsync("Technician");
            await Page.Locator("#technicianEmail").FillAsync(email);
            await Page.Locator("#technicianContact").FillAsync("09123456789");
            await Page.Locator("#technicianPassword").FillAsync(TechPassword);

            await Page.Locator(
                "#addTechnicianModal button[type='submit']").ClickAsync();

            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            techId = Convert.ToInt32(await QueryAsync(
                @"SELECT TechnicianID FROM technicians t
                  JOIN users u ON u.UserID=t.UserID
                  WHERE u.Email=@email",
                Param("@email", email)));

            Assert.That(techId, Is.GreaterThan(0),
                "Technician account should be created.");
        }

        private async Task EditModalAsync()
        {
            await Page.GotoAsync($"{BaseUrl}/Admin/Technicians");

            var row = Page.Locator("tr").Filter(
                new() { HasText = email });

            await row.Locator(
                "button[data-bs-target='#editTechnicianModal']").ClickAsync();
        }

        private async Task TerminateAsync()
        {
            await EditModalAsync();

            await Page.Locator(
                "#editTechnicianModal [data-terminate-open]")
                .ClickAsync();

            await Page.Locator(
                "#editTechnicianTerminateConfirm button[type='submit']")
                .ClickAsync();

            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }

        private async Task<int> CreateTicketAsync(
            string status, int? assignedId)
        {
            var requester = Convert.ToInt32(await QueryAsync(
                "SELECT UserID FROM users WHERE Role NOT IN ('Admin','Technician') LIMIT 1"));

            var category = Convert.ToInt32(await QueryAsync(
                "SELECT CategoryID FROM ticketcategories LIMIT 1"));

            await using var db = await Db.OpenConnectionAsync();

            await using var cmd = new MySqlCommand(@"
                INSERT INTO supporttickets
                (RequesterID, CategoryID, AssignedTechnicianID, Subject,
                 Description, Priority, Status, DateSubmitted)
                VALUES
                (@r, @c, @t, @s, @d, 'Medium', @status, NOW())", db);

            cmd.Parameters.AddWithValue("@r", requester);
            cmd.Parameters.AddWithValue("@c", category);
            cmd.Parameters.AddWithValue("@t",
                assignedId.HasValue ? assignedId.Value : DBNull.Value);
            cmd.Parameters.AddWithValue("@s", "Test " + Guid.NewGuid());
            cmd.Parameters.AddWithValue("@d", "Temporary test ticket");
            cmd.Parameters.AddWithValue("@status", status);

            await cmd.ExecuteNonQueryAsync();

            ticketId = Convert.ToInt32(cmd.LastInsertedId);
            return ticketId;
        }

        [TearDown]
        public async Task Cleanup()
        {
            if (ticketId > 0)
            {
                foreach (var table in new[]
                {
                    "TicketStatusHistories",
                    "TicketUpdates"
                })
                {
                    await ExecuteSqlAsync(
                        $"DELETE FROM {table} WHERE TicketID=@id",
                        Param("@id", ticketId));
                }

                await ExecuteSqlAsync(
                    "DELETE FROM supporttickets WHERE TicketID=@id",
                    Param("@id", ticketId));
            }

            if (!string.IsNullOrEmpty(email))
            {
                await ExecuteSqlAsync(
                    @"DELETE t FROM technicians t
                      JOIN users u ON u.UserID=t.UserID
                      WHERE u.Email=@email",
                    Param("@email", email));

                await ExecuteSqlAsync(
                    "DELETE FROM users WHERE Email=@email",
                    Param("@email", email));
            }
        }

        // TC-10 - TEC-1 to TEC-4
        [Test]
        public async Task TC10_Admin_CanCreateAndViewTechnician()
        {
            await CreateTechAsync();

            Assert.That(await UserAsync("Role"), Is.EqualTo("Technician"));
            Assert.That(await UserAsync("FirstName"), Is.EqualTo("Test"));
            Assert.That(await UserAsync("LastName"), Is.EqualTo("Technician"));
            Assert.That(await UserAsync("ContactNumber"), Is.EqualTo("09123456789"));

            var linked = await QueryAsync(
                @"SELECT COUNT(*) FROM technicians t
                  JOIN users u ON t.UserID=u.UserID
                  WHERE u.Email=@email",
                Param("@email", email));

            Assert.That(Convert.ToInt32(linked), Is.EqualTo(1));

            await Page.GotoAsync($"{BaseUrl}/Admin/Technicians");

            Assert.That(
                await Page.Locator("tr").Filter(
                    new() { HasText = email }).CountAsync(),
                Is.EqualTo(1));
        }

        // TC-11 - TEC-5 to TEC-7
        [Test]
        public async Task TC11_Admin_CanEditTerminateAndReactivateTechnician()
        {
            await CreateTechAsync();

            await EditModalAsync();

            await Page.Locator("#editTechnicianFirstName")
                .FillAsync("Updated");

            await Page.Locator(
                "#editTechnicianModal .save-user-button").ClickAsync();

            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            Assert.That(await UserAsync("FirstName"), Is.EqualTo("Updated"));

            await TerminateAsync();

            Assert.That(
                await UserAsync("AccountStatus"),
                Is.EqualTo("terminated"));

            await EditModalAsync();

            await Page.Locator("#editTechnicianReactivate").ClickAsync();
            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            Assert.That(
                await UserAsync("AccountStatus"),
                Is.EqualTo("active"));

            Assert.That(
                await TechAsync("Availability"),
                Is.EqualTo("Available"));
        }

        // TC-12 - TEC-8 to TEC-10
        [Test]
        public async Task TC12_TechnicianAvailabilityAndAssignmentRestrictions()
        {
            await CreateTechAsync();

            var techContext = await Browser.NewContextAsync();

            try
            {
                var techPage = await techContext.NewPageAsync();

                await techPage.GotoAsync($"{BaseUrl}/Account/Login");
                await techPage.Locator("input[name='Email']").FillAsync(email);
                await techPage.Locator("input[name='Password']").FillAsync(TechPassword);
                await techPage.Locator("button[type='submit']").ClickAsync();
                await techPage.WaitForLoadStateAsync(LoadState.NetworkIdle);

                await techPage.GotoAsync(
                    $"{BaseUrl}/Technician/Availability");

                foreach (var value in new[]
                {
                    "Available", "Busy", "Unavailable"
                })
                {
                    Assert.That(
                        await techPage.Locator(
                            $"input[name='availability'][value='{value}']")
                            .CountAsync(),
                        Is.EqualTo(1));
                }

                await techPage.Locator(
                    "input[name='availability'][value='Busy']").CheckAsync();

                await techPage.Locator("button.save-button").ClickAsync();
                await techPage.WaitForLoadStateAsync(LoadState.NetworkIdle);

                Assert.That(
                    await TechAsync("Availability"),
                    Is.EqualTo("Busy"));
            }
            finally
            {
                await techContext.CloseAsync();
            }

            await ExecuteSqlAsync(
                @"UPDATE technicians
                  SET Availability='Unavailable'
                  WHERE TechnicianID=@id",
                Param("@id", techId));

            int id = await CreateTicketAsync("Open", null);

            await Page.GotoAsync($"{BaseUrl}/Admin/Tickets");

            var row = Page.Locator("tr").Filter(
                new()
                {
                    Has = Page.Locator($"td:has-text('#{id}')")
                });

            await row.Locator(".table-action-button").ClickAsync();

            Assert.That(
                await Page.Locator(
                    $"#assignTechnicianSelect option[value='{techId}']")
                    .CountAsync(),
                Is.EqualTo(0),
                "Unavailable technician should not be offered for assignment.");
        }

        // TC-13 - TEC-11, TEC-12
        [Test]
        public async Task TC13_TerminationShouldReopenUnfinishedTickets()
        {
            await CreateTechAsync();

            int id = await CreateTicketAsync("In Progress", techId);

            await TerminateAsync();

            Assert.That(
                await UserAsync("AccountStatus"),
                Is.EqualTo("terminated"));

            Assert.That(
                await TechAsync("Availability"),
                Is.EqualTo("Unavailable"));

            var assigned = await QueryAsync(
                @"SELECT AssignedTechnicianID
                  FROM supporttickets WHERE TicketID=@id",
                Param("@id", id));

            var status = await QueryAsync(
                "SELECT Status FROM supporttickets WHERE TicketID=@id",
                Param("@id", id));

            var updated = await QueryAsync(
                "SELECT LastUpdated FROM supporttickets WHERE TicketID=@id",
                Param("@id", id));

            Assert.That(
                assigned == null || assigned == DBNull.Value,
                Is.True);

            Assert.That(status?.ToString(), Is.EqualTo("Open"));

            Assert.That(
                updated == null || updated == DBNull.Value,
                Is.False);
        }
    }
}
