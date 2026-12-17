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
    public class TrackingTests : TestBase
    {
        private int _ticketId;
        private string _ticketSubject = "";

        private async Task<int> GetUserIdAsync(string email)
        {
            var result = await GetValueAsync(
                "SELECT UserID FROM users WHERE Email=@email LIMIT 1",
                Param("@email", email));

            Assert.That(result, Is.Not.Null,
                $"User account not found: {email}");

            return Convert.ToInt32(result);
        }

        private async Task<int> GetTechnicianIdAsync()
        {
            var result = await GetValueAsync(
                @"SELECT t.TechnicianID
                  FROM technicians t
                  JOIN users u ON t.UserID = u.UserID
                  WHERE u.Email = @email
                  LIMIT 1",
                Param("@email", TechnicianEmail));

            Assert.That(result, Is.Not.Null,
                "Technician account was not found.");

            return Convert.ToInt32(result);
        }

        private async Task<int> CreateTicketAsync()
        {
            int requesterId = await GetUserIdAsync(RequesterEmail);
            int technicianId = await GetTechnicianIdAsync();

            var category = await GetValueAsync(
                "SELECT CategoryID FROM ticketcategories LIMIT 1");

            Assert.That(category, Is.Not.Null,
                "A ticket category is required.");

            _ticketSubject = "Tracking Test " + Guid.NewGuid().ToString("N");

            await using var db = await Db.OpenConnectionAsync();

            await using var cmd = new MySqlCommand(@"
                INSERT INTO supporttickets
                (RequesterID, CategoryID, AssignedTechnicianID,
                 Subject, Description, Priority, Status, DateSubmitted)
                VALUES
                (@requester, @category, @technician,
                 @subject, @description, 'Medium', 'Open', NOW())", db);

            cmd.Parameters.AddRange(new[]
            {
                Param("@requester", requesterId),
                Param("@category", Convert.ToInt32(category)),
                Param("@technician", technicianId),
                Param("@subject", _ticketSubject),
                Param("@description", "Automated tracking test ticket.")
            });

            await cmd.ExecuteNonQueryAsync();

            _ticketId = checked((int)cmd.LastInsertedId);

            await using var historyCmd = new MySqlCommand(@"
                INSERT INTO TicketStatusHistories
                (TicketID, ChangedBy, ChangedByUserUserID, OldStatus, NewStatus, DateChanged)
                VALUES (@ticket, @user, @user, NULL, 'Open', NOW())", db);

            historyCmd.Parameters.AddWithValue("@ticket", _ticketId);
            historyCmd.Parameters.AddWithValue("@user", requesterId);

            await historyCmd.ExecuteNonQueryAsync();

            return _ticketId;
        }

        private async Task UpdateStatusAsync(
            int ticketId, string status, string note = "")
        {
            await LoginAsTechnicianAsync();

            await Page.GotoAsync(
                $"{BaseUrl}/Technician/TicketDetails/{ticketId}");

            await Page.Locator("#ticketStatus")
                .SelectOptionAsync(new SelectOptionValue { Label = status });

            await Page.Locator("#ticketNote").FillAsync(note);
            await Page.Locator("button.update-button").ClickAndWaitForPageAsync();
        }

        [TearDown]
        public async Task CleanupAsync()
        {
            if (_ticketId <= 0)
                return;

            await ExecuteSqlAsync(
                "DELETE FROM TicketStatusHistories WHERE TicketID=@id",
                Param("@id", _ticketId));

            await ExecuteSqlAsync(
                "DELETE FROM ticketupdates WHERE TicketID=@id",
                Param("@id", _ticketId));

            await ExecuteSqlAsync(
                "DELETE FROM supporttickets WHERE TicketID=@id",
                Param("@id", _ticketId));

            _ticketId = 0;
            _ticketSubject = "";
        }

        // TC-17 - TRK-1 to TRK-4
        [Test]
        public async Task TC17_TicketStatusAndVisibility()
        {
            int id = await CreateTicketAsync();

            await LoginAsTechnicianAsync();

            await Page.GotoAsync(
                $"{BaseUrl}/Technician/TicketDetails/{id}");

            var options = await Page.Locator("#ticketStatus option")
                .AllTextContentsAsync();

            Assert.That(options, Does.Contain("Open"));
            Assert.That(options, Does.Contain("In Progress"));
            Assert.That(options, Does.Contain("Resolved"));
            Assert.That(options, Does.Contain("Closed"));

            await LoginAsRequesterAsync();

            await Page.GotoAsync(
                $"{BaseUrl}/Employee/TicketDetails/{id}");

            await Expect(Page.Locator(".badge-status"))
                .ToContainTextAsync("Open");

            await Page.GotoAsync(
                $"{BaseUrl}/Tickets/Index?status=open");

            var row = Page.Locator(".tickets-table tbody tr")
                .Filter(new() { HasText = _ticketSubject });

            Assert.That(await row.CountAsync(), Is.EqualTo(1));

            await LoginAsTechnicianAsync();

            await Page.GotoAsync(
                $"{BaseUrl}/Technician/AssignedTickets");

            var technicianRow = Page.Locator(".tickets-table tbody tr")
                .Filter(new() { HasText = _ticketSubject });

            Assert.That(await technicianRow.CountAsync(), Is.EqualTo(1));

            await Expect(technicianRow).ToContainTextAsync("Open");
        }

        // TC-18 - TRK-5, TRK-6
        [Test]
        public async Task TC18_TechnicianCanUpdateTicketStatusAndNote()
        {
            int id = await CreateTicketAsync();

            const string note = "Work has started on this ticket.";

            await UpdateStatusAsync(id, "In Progress", note);

            var status = await GetValueAsync(
                "SELECT Status FROM supporttickets WHERE TicketID=@id",
                Param("@id", id));

            Assert.That(status?.ToString(), Is.EqualTo("In Progress"));

            var noteCount = await GetValueAsync(
                @"SELECT COUNT(*) FROM ticketupdates
                  WHERE TicketID=@id
                  AND UpdateType='Status Change'",
                Param("@id", id));

            Assert.That(Convert.ToInt32(noteCount), Is.GreaterThan(0));
        }

        [Test]
        public async Task TC18A_TechnicianCannotResolveOpenTicketDirectly()
        {
            int id = await CreateTicketAsync();

            await LoginAsTechnicianAsync();
            await Page.GotoAsync($"{BaseUrl}/Technician/TicketDetails/{id}");

            Assert.That(
                await Page.Locator("#ticketStatus option[value='Resolved']").IsDisabledAsync(),
                Is.True,
                "Resolved must be disabled while the ticket is Open.");

            var status = await GetValueAsync(
                "SELECT Status FROM supporttickets WHERE TicketID=@id",
                Param("@id", id));

            Assert.That(status?.ToString(), Is.EqualTo("Open"));

            await UpdateStatusAsync(id, "In Progress", "Work started.");
            await UpdateStatusAsync(id, "Resolved", "Issue resolved.");

            status = await GetValueAsync(
                "SELECT Status FROM supporttickets WHERE TicketID=@id",
                Param("@id", id));

            Assert.That(status?.ToString(), Is.EqualTo("Resolved"));
        }

        // TC-19 - TRK-7 to TRK-10
        [Test]
        public async Task TC19_StatusChangesAreRecordedWithDates()
        {
            int id = await CreateTicketAsync();
            int technicianUserId = await GetUserIdAsync(TechnicianEmail);

            await UpdateStatusAsync(id, "In Progress", "Work started.");
            await UpdateStatusAsync(id, "Resolved", "Issue resolved.");
            await UpdateStatusAsync(id, "Closed", "Ticket closed.");

            var historyCount = await GetValueAsync(
                @"SELECT COUNT(*) FROM TicketStatusHistories
                  WHERE TicketID=@ticket
                  AND ChangedBy=@user
                  AND (
                      (OldStatus='Open' AND NewStatus='In Progress')
                      OR
                      (OldStatus='In Progress' AND NewStatus='Resolved')
                      OR
                      (OldStatus='Resolved' AND NewStatus='Closed')
                  )
                  AND DateChanged IS NOT NULL",
                Param("@ticket", id),
                Param("@user", technicianUserId));

            Assert.That(
                Convert.ToInt32(historyCount),
                Is.GreaterThanOrEqualTo(3));

            var lastUpdated = await GetValueAsync(
                "SELECT LastUpdated FROM supporttickets WHERE TicketID=@id",
                Param("@id", id));

            Assert.That(lastUpdated, Is.Not.Null);
            Assert.That(lastUpdated, Is.Not.EqualTo(DBNull.Value));

            var resolvedDate = await GetValueAsync(
                "SELECT ResolvedDate FROM supporttickets WHERE TicketID=@id",
                Param("@id", id));

            Assert.That(resolvedDate, Is.Not.Null);
            Assert.That(resolvedDate, Is.Not.EqualTo(DBNull.Value));

            var closedDate = await GetValueAsync(
                "SELECT ClosedDate FROM supporttickets WHERE TicketID=@id",
                Param("@id", id));

            Assert.That(closedDate, Is.Not.Null);
            Assert.That(closedDate, Is.Not.EqualTo(DBNull.Value));
        }

        // TC-20 - TRK-11, TRK-12
        [Test]
        public async Task TC20_RequesterCanViewTicketUpdatesAndProgress()
        {
            int id = await CreateTicketAsync();

            const string note =
                "Tracking test update visible to requester.";

            await UpdateStatusAsync(id, "In Progress", note);

            await LoginAsRequesterAsync();

            await Page.GotoAsync(
                $"{BaseUrl}/Employee/TicketDetails/{id}");

            await Expect(Page.Locator(".badge-status"))
                .ToContainTextAsync("In Progress");

            await Expect(Page.Locator(".update-list"))
                .ToContainTextAsync(note);

            var tracker = Page.Locator(".tracker-steps");

            await Expect(tracker).ToContainTextAsync("Open");
            await Expect(tracker).ToContainTextAsync("In Progress");
            await Expect(tracker).ToContainTextAsync("Resolved");
            await Expect(tracker).ToContainTextAsync("Closed");
        }
    }
}