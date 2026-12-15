
using Microsoft.Playwright;
using MySqlConnector;
using NUnit.Framework;
using TickITTest.Utils;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace TickITTest.Test
{
    [TestFixture]
    [NonParallelizable]
    public class AssignmentTests : TestBase
    {
        private const string TechnicianEmail = "technician@test.com";
        private const string TechnicianPassword = "Tech123!";

        private readonly List<int> ticketIds = new();
        private int secondTechId;
        private string secondTechEmail = "";

        [SetUp]
        public async Task Setup()
        {
            await LoginAsAdminAsync();

            Assert.That(Page.Url, Does.Contain("/Admin"));
        }

        private async Task<int> CreateTicketAsync(string status = "Open")
        {
            var requester = await GetValueAsync(
                "SELECT UserID FROM users WHERE Role NOT IN ('Admin','Technician') LIMIT 1");

            var category = await GetValueAsync(
                "SELECT CategoryID FROM ticketcategories LIMIT 1");

            Assert.That(requester, Is.Not.Null,
                "A requester account is required.");

            Assert.That(category, Is.Not.Null,
                "A ticket category is required.");

            await using var db = await Db.OpenConnectionAsync();

            await using var cmd = new MySqlCommand(@"
                INSERT INTO supporttickets
                (RequesterID, CategoryID, Subject, Description,
                 Priority, Status, DateSubmitted)
                VALUES
                (@requester, @category, @subject, @description,
                 'Medium', @status, NOW())", db);

            cmd.Parameters.AddWithValue("@requester", requester);
            cmd.Parameters.AddWithValue("@category", category);
            cmd.Parameters.AddWithValue("@subject", "ASN Test " + Guid.NewGuid());
            cmd.Parameters.AddWithValue("@description", "Assignment test ticket.");
            cmd.Parameters.AddWithValue("@status", status);

            await cmd.ExecuteNonQueryAsync();

            int id = checked((int)cmd.LastInsertedId);
            ticketIds.Add(id);

            return id;
        }

        private async Task<int> GetExistingTechnicianIdAsync()
        {
            var result = await GetValueAsync(@"
                SELECT t.TechnicianID
                FROM technicians t
                JOIN users u ON u.UserID = t.UserID
                WHERE u.Email = @email
                  AND u.AccountStatus = 'active'
                  AND t.Availability IN ('Available', 'Busy')
                LIMIT 1",
                Param("@email", TechnicianEmail));

            Assert.That(result, Is.Not.Null,
                "The existing active technician test account is required.");

            return Convert.ToInt32(result);
        }

        private async Task CreateSecondTechnicianAsync()
        {
            secondTechEmail = $"asn_{Guid.NewGuid():N}@test.com";

            await using var db = await Db.OpenConnectionAsync();

            await using var userCmd = new MySqlCommand(@"
                INSERT INTO users
                (FirstName, LastName, Email, PasswordHash,
                 ContactNumber, Department, Role, AccountStatus)
                VALUES
                ('Assignment', 'Technician', @email, 'TEST_ONLY',
                 '09123456789', 'IT Department', 'Technician', 'active')", db);

            userCmd.Parameters.AddWithValue("@email", secondTechEmail);
            await userCmd.ExecuteNonQueryAsync();

            int userId = checked((int)userCmd.LastInsertedId);

            await using var techCmd = new MySqlCommand(@"
                INSERT INTO technicians
                (UserID, Specialization, Availability)
                VALUES (@userId, 'Technical Support', 'Available')", db);

            techCmd.Parameters.AddWithValue("@userId", userId);
            await techCmd.ExecuteNonQueryAsync();

            secondTechId = checked((int)techCmd.LastInsertedId);
        }

        private async Task OpenTicketAsync(int id)
        {
            await Page.GotoAsync($"{BaseUrl}/Admin/Tickets");

            var row = Page.Locator("tr").Filter(
                new() { Has = Page.Locator($"td:first-child:text-is('#{id}')") });

            await row.Locator(".table-action-button").ClickAsync();
            await Page.Locator("#viewTicketModal").WaitForAsync(new() { State = WaitForSelectorState.Visible });
        }

        private async Task AssignTechnicianAsync(int ticketId, int technicianId)
        {
            await OpenTicketAsync(ticketId);

            await Page.Locator("#assignTechnicianSelect")
                .SelectOptionAsync(technicianId.ToString());

            await Page.Locator("#assignTechnicianButton").ClickAsync();
            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }

        [TearDown]
        public async Task Cleanup()
        {
            foreach (int id in ticketIds)
            {
                foreach (string table in new[]
                {
                    "TicketStatusHistories", "TicketUpdates"
                })
                {
                    await ExecuteSqlAsync(
                        $"DELETE FROM {table} WHERE TicketID=@id",
                        Param("@id", id));
                }

                await ExecuteSqlAsync(
                    "DELETE FROM supporttickets WHERE TicketID=@id",
                    Param("@id", id));
            }

            if (!string.IsNullOrEmpty(secondTechEmail))
            {
                await ExecuteSqlAsync(@"
                    DELETE t FROM technicians t
                    JOIN users u ON u.UserID = t.UserID
                    WHERE u.Email = @email",
                    Param("@email", secondTechEmail));

                await ExecuteSqlAsync(
                    "DELETE FROM users WHERE Email=@email",
                    Param("@email", secondTechEmail));
            }

            ticketIds.Clear();
            secondTechId = 0;
            secondTechEmail = "";
        }

        // TC-14 - ASN-1, ASN-2, ASN-3
        [Test]
        public async Task TC14_Admin_CanViewAndReviewTickets()
        {
            int id = await CreateTicketAsync();

            await Page.GotoAsync($"{BaseUrl}/Admin/Tickets");

            Assert.That(
                await Page.Locator("table").IsVisibleAsync(),
                Is.True);

            string headings = await Page.Locator("table thead").InnerTextAsync();

            foreach (string heading in new[]
            {
                "Ticket ID", "Subject", "Employee", "Category",
                "Priority", "Assigned Technician", "Status"
            })
            {
                Assert.That(headings, Does.Contain(heading).IgnoreCase);
            }

            await OpenTicketAsync(id);

            Assert.That(
                await Page.Locator("#viewTicketModal").IsVisibleAsync(),
                Is.True);
        }

        // TC-15 - ASN-4, ASN-6, ASN-7, ASN-8
        [Test]
        public async Task TC15_Admin_CanAssignEligibleTechnician()
        {
            int existingTechId = await GetExistingTechnicianIdAsync();

            await CreateSecondTechnicianAsync();
            int id = await CreateTicketAsync();

            await ExecuteSqlAsync(
                "UPDATE technicians SET Availability='Unavailable' WHERE TechnicianID=@id",
                Param("@id", secondTechId));

            await OpenTicketAsync(id);

            Assert.That(
                await Page.Locator(
                    $"#assignTechnicianSelect option[value='{secondTechId}']")
                    .CountAsync(),
                Is.EqualTo(0));

            await Page.Locator("#assignTechnicianSelect")
                .SelectOptionAsync(existingTechId.ToString());

            await Page.Locator("#assignTechnicianButton").ClickAsync();
            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            var assigned = await GetValueAsync(
                "SELECT AssignedTechnicianID FROM supporttickets WHERE TicketID=@id",
                Param("@id", id));

            Assert.That(Convert.ToInt32(assigned), Is.EqualTo(existingTechId));

            var updated = await GetValueAsync(
                "SELECT LastUpdated FROM supporttickets WHERE TicketID=@id",
                Param("@id", id));

            Assert.That(updated, Is.Not.Null);
            Assert.That(updated, Is.Not.EqualTo(DBNull.Value));

            await using var techContext = await Browser.NewContextAsync();

            try
            {
                var techPage = await techContext.NewPageAsync();

                await techPage.GotoAsync($"{BaseUrl}/Account/Login");
                await techPage.Locator("input[name='Email']").FillAsync(TechnicianEmail);
                await techPage.Locator("input[name='Password']").FillAsync(TechnicianPassword);
                await techPage.Locator("button[type='submit']").ClickAsync();
                await techPage.WaitForLoadStateAsync(LoadState.NetworkIdle);

                Assert.That(techPage.Url, Does.Contain("/Technician"));

                await techPage.GotoAsync($"{BaseUrl}/Technician/AssignedTickets");

                Assert.That(
                    await techPage.Locator("body").InnerTextAsync(),
                    Does.Contain(id.ToString()));
            }
            finally
            {
                await techContext.CloseAsync();
            }
        }

        // TC-16 - ASN-5, ASN-9
        [Test]
        public async Task TC16_Admin_CanReassignOnlyUnfinishedTickets()
        {
            int originalTechId = await GetExistingTechnicianIdAsync();

            await CreateSecondTechnicianAsync();

            int unfinishedTicketId = await CreateTicketAsync();

            await ExecuteSqlAsync(@"
                UPDATE supporttickets
                SET AssignedTechnicianID=@tech
                WHERE TicketID=@id",
                Param("@tech", originalTechId),
                Param("@id", unfinishedTicketId));

            await AssignTechnicianAsync(unfinishedTicketId, secondTechId);

            var reassigned = await GetValueAsync(
                "SELECT AssignedTechnicianID FROM supporttickets WHERE TicketID=@id",
                Param("@id", unfinishedTicketId));

            Assert.That(
                Convert.ToInt32(reassigned),
                Is.EqualTo(secondTechId));

            foreach (string status in new[] { "Resolved", "Closed" })
            {
                int finishedTicketId = await CreateTicketAsync(status);

                await OpenTicketAsync(finishedTicketId);

                Assert.That(
                    await Page.Locator("#assignTechnicianForm").IsVisibleAsync(),
                    Is.False,
                    $"{status} tickets should not display the assignment form.");
            }
        }
    }
}
