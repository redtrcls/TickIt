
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
    public class HistoryTests : TestBase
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

        private async Task<string> GetUserFullNameAsync(string email)
        {
            var result = await GetValueAsync(
                @"SELECT CONCAT(FirstName, ' ', LastName)
                  FROM users WHERE Email=@email LIMIT 1",
                Param("@email", email));

            return result?.ToString() ?? "";
        }

        private async Task<int> GetTechnicianIdAsync()
        {
            var result = await GetValueAsync(
                @"SELECT t.TechnicianID
                  FROM technicians t
                  JOIN users u ON t.UserID = u.UserID
                  WHERE u.Email=@email LIMIT 1",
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

            _ticketSubject = "History Test " + Guid.NewGuid().ToString("N");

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
                Param("@description", "Automated history test ticket.")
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

        private async Task AddUpdateAsync(
            int ticketId, int userId, string type, string content)
        {
            await ExecuteSqlAsync(
                @"INSERT INTO ticketupdates
                  (TicketID, UserID, UpdateType, Content, DateUpdated)
                  VALUES (@ticket, @user, @type, @content, NOW())",
                Param("@ticket", ticketId),
                Param("@user", userId),
                Param("@type", type),
                Param("@content", content));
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
            await Page.Locator("button.update-button").ClickAsync();

            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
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

        // TC-21 - HIS-1 to HIS-4
        [Test]
        public async Task TC21_TicketActivityHistory_ShouldRecordDetails()
        {
            int id = await CreateTicketAsync();
            int userId = await GetUserIdAsync(RequesterEmail);

            const string content = "History activity test.";

            await AddUpdateAsync(id, userId, "Comment", content);

            var activityCount = await GetValueAsync(
                "SELECT COUNT(*) FROM ticketupdates WHERE TicketID=@id",
                Param("@id", id));

            Assert.That(Convert.ToInt32(activityCount), Is.GreaterThan(0));

            var activityType = await GetValueAsync(
                @"SELECT UpdateType FROM ticketupdates
                  WHERE TicketID=@id ORDER BY UpdateID DESC LIMIT 1",
                Param("@id", id));

            Assert.That(activityType?.ToString(), Is.EqualTo("Comment"));

            var responsibleUser = await GetValueAsync(
                @"SELECT UserID FROM ticketupdates
                  WHERE TicketID=@id ORDER BY UpdateID DESC LIMIT 1",
                Param("@id", id));

            Assert.That(Convert.ToInt32(responsibleUser), Is.EqualTo(userId));

            var contentAndDate = await GetValueAsync(
                @"SELECT COUNT(*) FROM ticketupdates
                  WHERE TicketID=@id
                  AND Content=@content
                  AND DateUpdated IS NOT NULL",
                Param("@id", id),
                Param("@content", content));

            Assert.That(Convert.ToInt32(contentAndDate), Is.EqualTo(1));
        }

        // TC-22 - HIS-5, HIS-6
        [Test]
        public async Task TC22_StatusHistory_ShouldRecordTransitionsSeparately()
        {
            int id = await CreateTicketAsync();

            var historyCount = await GetValueAsync(
                "SELECT COUNT(*) FROM TicketStatusHistories WHERE TicketID=@id",
                Param("@id", id));

            Assert.That(Convert.ToInt32(historyCount), Is.GreaterThan(0));

            await UpdateStatusAsync(
                id, "In Progress", "History status transition test.");

            int technicianUserId = await GetUserIdAsync(TechnicianEmail);

            var transition = await GetValueAsync(
                @"SELECT COUNT(*) FROM TicketStatusHistories
                  WHERE TicketID=@ticket
                  AND ChangedBy=@user
                  AND OldStatus='Open'
                  AND NewStatus='In Progress'
                  AND DateChanged IS NOT NULL",
                Param("@ticket", id),
                Param("@user", technicianUserId));

            Assert.That(Convert.ToInt32(transition), Is.GreaterThan(0));
        }

        // TC-23 - HIS-7, HIS-8
        [Test]
        public async Task TC23_RequesterCanViewTicketHistoryAndUpdateDetails()
        {
            int id = await CreateTicketAsync();
            int userId = await GetUserIdAsync(RequesterEmail);

            string author = await GetUserFullNameAsync(RequesterEmail);
            const string content = "Visible history test update.";

            await AddUpdateAsync(id, userId, "Comment", content);

            await LoginAsRequesterAsync();

            await Page.GotoAsync(
                $"{BaseUrl}/Employee/TicketDetails/{id}");

            var updateList = Page.Locator(".update-list");

            await Expect(updateList).ToContainTextAsync(content);
            await Expect(Page.Locator("body"))
                .ToContainTextAsync("Ticket Updates");

            await Expect(updateList).ToContainTextAsync(author);

            string displayedDate = DateTime.Now.ToString("MMM dd, yyyy");

            await Expect(updateList).ToContainTextAsync(displayedDate);
        }
    }
}
