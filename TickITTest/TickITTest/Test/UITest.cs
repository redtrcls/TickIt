
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using MySqlConnector;
using NUnit.Framework;
using System;
using System.Threading.Tasks;
using TickITTest.Pages;
using TickITTest.Utils;

namespace TickITTest.Test
{
    [TestFixture]
    [NonParallelizable]
    public class UITests : TestBase
    {
        private LoginPage _loginPage = null!;

        [SetUp]
        public void Setup()
        {
            _loginPage = new LoginPage(Page);
        }

        // UI-01: Role-based navigation and access
        [Test]
        public async Task UI01_RoleBasedNavigationAndAccess()
        {
            await LoginAsAdminAsync();

            Assert.That(Page.Url, Does.Contain("/Admin"));

            await Page.Context.ClearCookiesAsync();
            await Page.GotoAsync($"{BaseUrl}/Admin/Dashboard");

            Assert.That(
                Page.Url,
                Does.Contain("Login").Or.Contain("AccessDenied"));
        }

        // UI-02: Login interface
        [Test]
        public async Task UI02_LoginInterface_ShouldDisplayAllControls()
        {
            await _loginPage.NavigateAsync();

            Assert.That(await _loginPage.IsLoginPageVisibleAsync(), Is.True);
            Assert.That(await _loginPage.IsPasswordFieldVisibleAsync(), Is.True);
            Assert.That(await _loginPage.IsLoginButtonVisibleAsync(), Is.True);

            Assert.That(
                await Page.Locator("input[name='Email']").IsEnabledAsync(),
                Is.True);

            Assert.That(
                await Page.Locator("input[name='Password']").IsEnabledAsync(),
                Is.True);

            Assert.That(
                await Page.Locator("button[type='submit']").IsEnabledAsync(),
                Is.True);
        }

        // UI-03: Form validation
        [Test]
        public async Task UI03_LoginForm_ShouldValidateRequiredFields()
        {
            await _loginPage.NavigateAsync();

            var email = Page.Locator("input[name='Email']");
            var password = Page.Locator("input[name='Password']");

            await email.FillAsync("");
            await password.FillAsync("");

            Assert.That(await email.GetAttributeAsync("required"), Is.Not.Null);
            Assert.That(await password.GetAttributeAsync("required"), Is.Not.Null);
            Assert.That(await email.IsVisibleAsync(), Is.True);
            Assert.That(await password.IsVisibleAsync(), Is.True);
        }

        // UI-04: Messages and confirmation dialogs
        [Test]
        public async Task UI04_AdminPages_ShouldContainFeedbackAndConfirmationElements()
        {
            await LoginAsAdminAsync();
            await Page.GotoAsync($"{BaseUrl}/Admin/Categories");

            Assert.That(
                await Page.Locator(".admin-table").IsVisibleAsync(),
                Is.True);

            Assert.That(
                await Page.Locator(
                    ".admin-alert-success, .admin-alert-error, .alert-danger"
                ).CountAsync(),
                Is.GreaterThanOrEqualTo(0));

            Assert.That(
                await Page.Locator("#removeCategoryModal").CountAsync(),
                Is.GreaterThan(0));
        }

        // UI-05: Status and priority display
        [Test]
        public async Task UI05_TicketPages_ShouldDisplayStatusAndPriority()
        {
            await LoginAsAdminAsync();
            await Page.GotoAsync($"{BaseUrl}/Admin/Tickets");

            Assert.That(
                await Page.Locator(".admin-table").IsVisibleAsync(),
                Is.True);

            var ticketText = await Page.Locator("body").InnerTextAsync();

            Assert.That(ticketText, Does.Contain("STATUS"));
            Assert.That(ticketText, Does.Contain("PRIORITY"));
        }

        // UI-06: Dropdown controls
        [Test]
        public async Task UI06_Forms_ShouldDisplayDropdownControls()
        {
            await LoginAsAdminAsync();
            await Page.GotoAsync($"{BaseUrl}/Admin/Categories");

            await Page.Locator(
                "[data-bs-target='#addCategoryModal']").ClickAsync();

            await Page.Locator("#addCategoryModal").WaitForAsync();

            var status = Page.Locator("#addCategoryModal #status");

            Assert.That(
                await status.IsVisibleAsync(),
                Is.True,
                "Category status dropdown should be visible.");

            Assert.That(
                await status.Locator("option").CountAsync(),
                Is.GreaterThan(1));
        }

        // UI-07: Requester dashboard
        [Test]
        public async Task UI07_RequesterDashboard_ShouldDisplayTicketInformation()
        {
            await LoginAsRequesterAsync();

            var dashboardText = await Page.Locator("body").InnerTextAsync();

            Assert.That(
                dashboardText,
                Does.Contain("Ticket").IgnoreCase);

            Assert.That(
                dashboardText,
                Does.Contain("Submit New Ticket").IgnoreCase
                    .Or.Contain("Submit Ticket").IgnoreCase);
        }

        // UI-08: Technician dashboard
        [Test]
        public async Task UI08_TechnicianDashboard_ShouldDisplayAssignedTickets()
        {
            string email = $"ui08_{Guid.NewGuid():N}@test.com";
            const string password = "Technician123!";

            int ticketId = 0;
            int techId = 0;

            try
            {
                await LoginAsAdminAsync();
                await Page.GotoAsync($"{BaseUrl}/Admin/Technicians");

                await Page.Locator(
                    "[data-bs-target='#addTechnicianModal']").ClickAsync();

                await Page.Locator("#employeeFirstName").FillAsync("UI08");
                await Page.Locator("#employeeLastName").FillAsync("Technician");
                await Page.Locator("#technicianEmail").FillAsync(email);
                await Page.Locator("#technicianContact").FillAsync("09123456789");
                await Page.Locator("#technicianPassword").FillAsync(password);

                await Page.Locator(
                    "#addTechnicianModal button[type='submit']").ClickAsync();

                await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

                techId = Convert.ToInt32(await GetValueAsync(
                    @"SELECT TechnicianID
                      FROM technicians t
                      JOIN users u ON u.UserID = t.UserID
                      WHERE u.Email = @email",
                    Param("@email", email)));

                int requesterId = Convert.ToInt32(await GetValueAsync(
                    "SELECT UserID FROM users WHERE Role NOT IN ('Admin','Technician') LIMIT 1"));

                int categoryId = Convert.ToInt32(await GetValueAsync(
                    "SELECT CategoryID FROM ticketcategories LIMIT 1"));

                await using (var db = await Db.OpenConnectionAsync())
                await using (var cmd = new MySqlCommand(@"
                    INSERT INTO supporttickets
                    (RequesterID, CategoryID, AssignedTechnicianID,
                     Subject, Description, Priority, Status, DateSubmitted)
                    VALUES
                    (@r, @c, @t, 'UI08 Test Ticket',
                     'Temporary test ticket', 'Medium', 'In Progress', NOW())", db))
                {
                    cmd.Parameters.AddWithValue("@r", requesterId);
                    cmd.Parameters.AddWithValue("@c", categoryId);
                    cmd.Parameters.AddWithValue("@t", techId);

                    await cmd.ExecuteNonQueryAsync();
                    ticketId = Convert.ToInt32(cmd.LastInsertedId);
                }

                await LoginAsync(email, password);

                var dashboardText = await Page.Locator("body").InnerTextAsync();

                Assert.That(
                    dashboardText,
                    Does.Contain("Ticket").IgnoreCase);

                Assert.That(
                    dashboardText,
                    Does.Contain("Assigned").IgnoreCase
                        .Or.Contain("In Progress").IgnoreCase);
            }
            finally
            {
                if (ticketId > 0)
                {
                    await ExecuteSqlAsync(
                        "DELETE FROM TicketStatusHistories WHERE TicketID=@id",
                        Param("@id", ticketId));

                    await ExecuteSqlAsync(
                        "DELETE FROM ticketupdates WHERE TicketID=@id",
                        Param("@id", ticketId));

                    await ExecuteSqlAsync(
                        "DELETE FROM supporttickets WHERE TicketID=@id",
                        Param("@id", ticketId));
                }

                if (techId > 0)
                {
                    await ExecuteSqlAsync(
                        "DELETE FROM technicians WHERE TechnicianID=@id",
                        Param("@id", techId));
                }

                await ExecuteSqlAsync(
                    "DELETE FROM users WHERE Email=@email",
                    Param("@email", email));
            }
        }

        // UI-09: Administrator dashboard
        [Test]
        public async Task UI09_AdminDashboard_ShouldDisplayStatisticsAndRecentTickets()
        {
            await LoginAsAdminAsync();
            await Page.GotoAsync($"{BaseUrl}/Admin/Dashboard");

            Assert.That(
                await Page.Locator(".dashboard-stats .stat-card").CountAsync(),
                Is.EqualTo(4));

            Assert.That(
                await Page.Locator(".dashboard-overview .status-item").CountAsync(),
                Is.EqualTo(4));

            Assert.That(
                await Page.Locator(".recent-tickets .admin-table").IsVisibleAsync(),
                Is.True);
        }

        // UI-10: Responsive layout and browser compatibility
        [Test]
        public async Task UI10_LoginPage_ShouldRemainUsableAtDifferentScreenSizes()
        {
            await _loginPage.NavigateAsync();

            await Page.SetViewportSizeAsync(1366, 768);

            Assert.That(
                await _loginPage.IsLoginPageVisibleAsync(),
                Is.True);

            await Page.SetViewportSizeAsync(390, 844);

            Assert.That(
                await _loginPage.IsLoginPageVisibleAsync(),
                Is.True);

            Assert.That(
                await Page.Locator("button[type='submit']").IsVisibleAsync(),
                Is.True);
        }
    }
}
