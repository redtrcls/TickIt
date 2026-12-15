using Microsoft.Playwright;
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
    public class AdminTests : TestBase
    {
        private AdminPage _admin = null!;

        private Task<object?> DB(string sql, params MySqlParameter[] p)
            => GetValueAsync(sql, p);

        private Task<int> Exec(string sql, params MySqlParameter[] p)
            => ExecuteSqlAsync(sql, p);

        private static string Unique(string prefix)
            => prefix + Guid.NewGuid().ToString("N")[..8];

        private async Task Open(string page)
        {
            await LoginAsAdminAsync();
            _admin = new AdminPage(Page, BaseUrl);

            switch (page)
            {
                case "Dashboard": await _admin.GoToDashboardAsync(); break;
                case "Profile": await _admin.GoToProfileAsync(); break;
                case "Employees": await _admin.GoToEmployeesAsync(); break;
                case "Technicians": await _admin.GoToTechniciansAsync(); break;
                case "Categories": await _admin.GoToCategoriesAsync(); break;
                case "Tickets": await _admin.GoToTicketsAsync(); break;
                default: throw new ArgumentException("Unknown page: " + page);
            }
        }

        private async Task AddRequester(string email)
        {
            await Open("Employees");
            await Page.Locator(".add-user-button").ClickAsync();

            var modal = Page.Locator("#addEmployeeModal");
            await modal.Locator("#employeeFirstName").FillAsync("Test");
            await modal.Locator("#employeeLastName").FillAsync("Requester");
            await modal.Locator("#employeeEmail").FillAsync(email);
            await modal.Locator("#employeeContact").FillAsync("09123456789");
            await modal.Locator("#employeeDepartment")
                .SelectOptionAsync(new SelectOptionValue { Label = "IT" });
            await modal.Locator("#employeePassword").FillAsync("Requester123!");
            await modal.Locator("button[type='submit']").ClickAsync();
            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }

        private async Task AddTechnician(string email)
        {
            await Open("Technicians");
            await Page.Locator(".add-user-button").ClickAsync();

            var modal = Page.Locator("#addTechnicianModal");
            await modal.Locator("#employeeFirstName").FillAsync("Test");
            await modal.Locator("#employeeLastName").FillAsync("Technician");
            await modal.Locator("#technicianEmail").FillAsync(email);
            await modal.Locator("#technicianContact").FillAsync("09123456789");
            await modal.Locator("#technicianPassword").FillAsync("Technician123!");
            await modal.Locator("button[type='submit']").ClickAsync();
            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }

        private async Task AddCategory(string name)
        {
            await Open("Categories");
            await Page.Locator(".add-user-button").ClickAsync();

            var modal = Page.Locator("#addCategoryModal");
            await modal.Locator("#categoryName").FillAsync(name);
            await modal.Locator("#description").FillAsync("Admin test category");
            await modal.Locator("button[type='submit']").ClickAsync();
            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }

        private async Task DeleteRequester(string email)
        {
            await Exec("DELETE FROM users WHERE Email=@e", Param("@e", email));
        }

        private async Task DeleteTechnician(string email)
        {
            await Exec(
                @"DELETE FROM technicians
                  WHERE UserID IN (SELECT UserID FROM users WHERE Email=@e)",
                Param("@e", email));

            await DeleteRequester(email);
        }

        // TC-24: ADM-3, ADM-4
        [Test]
        public async Task TC24_ViewAndAddRequester()
        {
            string email = Unique("requester") + "@test.com";

            try
            {
                await Open("Employees");
                await Expect(Page.Locator(".admin-table")).ToBeVisibleAsync();
                await AddRequester(email);

                Assert.That(Convert.ToInt32(await DB(
                    "SELECT COUNT(*) FROM users WHERE Email=@e AND Role='user'",
                    Param("@e", email))), Is.EqualTo(1));
            }
            finally { await DeleteRequester(email); }
        }

        // TC-25: ADM-5, ADM-6
        [Test]
        public async Task TC25_EditRequesterAndUpdateStatus()
        {
            string email = Unique("edit") + "@test.com";

            try
            {
                await AddRequester(email);

                var row = Page.Locator(".admin-table tbody tr")
                    .Filter(new LocatorFilterOptions { HasText = email });

                await row.Locator(".table-action-button").First.ClickAsync();
                var modal = Page.Locator("#editEmployeeModal");

                await modal.Locator("#editEmployeeFirstName").FillAsync("Updated");
                await modal.Locator("#editEmployeePassword").FillAsync("Updated123!");
                await modal.Locator(".save-user-button").ClickAsync();
                await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

                Assert.That((await DB(
                    "SELECT FirstName FROM users WHERE Email=@e",
                    Param("@e", email)))?.ToString(), Is.EqualTo("Updated"));

                await Page.GotoAsync($"{BaseUrl}/Admin/Employees");
                row = Page.Locator(".admin-table tbody tr")
                    .Filter(new LocatorFilterOptions { HasText = email });

                await row.Locator(".table-action-button").First.ClickAsync();
                modal = Page.Locator("#editEmployeeModal");

                await modal.Locator("#editEmployeeStatus")
                    .SelectOptionAsync(new SelectOptionValue { Label = "Inactive" });
                await modal.Locator(".save-user-button").ClickAsync();
                await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

                Assert.That((await DB(
                    "SELECT AccountStatus FROM users WHERE Email=@e",
                    Param("@e", email)))?.ToString()?.ToLower(), Is.EqualTo("inactive"));
            }
            finally { await DeleteRequester(email); }
        }

        // TC-26: ADM-7, ADM-8
        [Test]
        public async Task TC26_TechnicianManagement()
        {
            string email = Unique("tech") + "@test.com";

            try
            {
                await Open("Technicians");
                await Expect(Page.Locator(".admin-table")).ToBeVisibleAsync();
                await AddTechnician(email);

                Assert.That(Convert.ToInt32(await DB(
                    "SELECT COUNT(*) FROM users WHERE Email=@e AND Role='Technician'",
                    Param("@e", email))), Is.EqualTo(1));

                await Page.GotoAsync($"{BaseUrl}/Admin/Technicians");
                var row = Page.Locator(".admin-table tbody tr")
                    .Filter(new LocatorFilterOptions { HasText = email });

                await row.Locator(".table-action-button").First.ClickAsync();
                var edit = Page.Locator("#editTechnicianModal");

                await edit.Locator("#editTechnicianFirstName").FillAsync("Updated");
                await edit.Locator(".save-user-button").ClickAsync();
                await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

                Assert.That((await DB(
                    "SELECT FirstName FROM users WHERE Email=@e",
                    Param("@e", email)))?.ToString(), Is.EqualTo("Updated"));

                await Page.GotoAsync($"{BaseUrl}/Admin/Technicians");
                row = Page.Locator(".admin-table tbody tr")
                    .Filter(new LocatorFilterOptions { HasText = email });

                await row.Locator(".table-action-button").First.ClickAsync();
                edit = Page.Locator("#editTechnicianModal");

                await edit.Locator("#editTechnicianTerminate").ClickAsync();
                await Page.Locator(
                    "#editTechnicianTerminateConfirm .terminate-confirm-button").ClickAsync();
                await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

                Assert.That((await DB(
                    "SELECT AccountStatus FROM users WHERE Email=@e",
                    Param("@e", email)))?.ToString()?.ToLower(), Is.EqualTo("terminated"));

                await Page.GotoAsync($"{BaseUrl}/Admin/Technicians");
                row = Page.Locator(".admin-table tbody tr")
                    .Filter(new LocatorFilterOptions { HasText = email });

                await row.Locator(".table-action-button").First.ClickAsync();
                await Page.Locator("#editTechnicianReactivate").ClickAsync();
                await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

                Assert.That((await DB(
                    "SELECT AccountStatus FROM users WHERE Email=@e",
                    Param("@e", email)))?.ToString()?.ToLower(), Is.EqualTo("active"));
            }
            finally { await DeleteTechnician(email); }
        }

        // TC-27: ADM-13
        [Test]
        public async Task TC27_AdminCanViewProfile()
        {
            await Open("Profile");
            await Expect(Page.Locator(".admin-profile-card")).ToBeVisibleAsync();
            await Expect(Page.Locator(".admin-profile-grid"))
                .ToContainTextAsync(AdminEmail);
            await Expect(Page.Locator(".admin-profile-grid"))
                .ToContainTextAsync("Admin");
        }

        // TC-28: ADM-9, ADM-10
        [Test]
        public async Task TC28_ViewAndAddCategory()
        {
            string name = Unique("Category");

            try
            {
                await Open("Categories");
                await Expect(Page.Locator(".admin-table")).ToBeVisibleAsync();
                await AddCategory(name);

                Assert.That(Convert.ToInt32(await DB(
                    "SELECT COUNT(*) FROM ticketcategories WHERE CategoryName=@n",
                    Param("@n", name))), Is.EqualTo(1));
            }
            finally
            {
                await Exec("DELETE FROM ticketcategories WHERE CategoryName=@n",
                    Param("@n", name));
            }
        }

        // TC-29: ADM-11, ADM-12
        [Test]
        public async Task TC29_CategoryRemovalRules()
        {
            string name = Unique("Category");
            string subject = Unique("AdminTicket");
            object? categoryId = null;

            try
            {
                await AddCategory(name);

                categoryId = await DB(
                    "SELECT CategoryID FROM ticketcategories WHERE CategoryName=@n",
                    Param("@n", name));

                var requester = await DB(
                    "SELECT UserID FROM users WHERE Email=@e",
                    Param("@e", RequesterEmail));

                Assert.That(categoryId, Is.Not.Null);
                Assert.That(requester, Is.Not.Null);

                await Exec(
                    @"INSERT INTO supporttickets
                      (RequesterID, CategoryID, Subject, Description,
                       Priority, Status, DateSubmitted)
                      VALUES (@u, @c, @s, 'Test ticket', 'Medium', 'Open', NOW())",
                    Param("@u", requester),
                    Param("@c", categoryId),
                    Param("@s", subject));

                await Page.GotoAsync($"{BaseUrl}/Admin/Categories");

                var row = Page.Locator(".admin-table tbody tr")
                    .Filter(new LocatorFilterOptions { HasText = name });

                await row.Locator(".table-action-button").ClickAsync();
                await Page.Locator(
                    "#removeCategoryModal .terminate-confirm-button").ClickAsync();

                Assert.That(Convert.ToInt32(await DB(
                    "SELECT COUNT(*) FROM ticketcategories WHERE CategoryID=@id",
                    Param("@id", categoryId))), Is.EqualTo(1));
            }
            finally
            {
                await Exec("DELETE FROM supporttickets WHERE Subject=@s",
                    Param("@s", subject));

                if (categoryId != null)
                    await Exec("DELETE FROM ticketcategories WHERE CategoryID=@id",
                        Param("@id", categoryId));
            }
        }

        // TC-30: ADM-1, ADM-2
        [Test]
        public async Task TC30_AdminDashboardAndStatistics()
        {
            await Open("Dashboard");

            await Expect(Page.Locator(".dashboard-stats")).ToBeVisibleAsync();
            await Expect(Page.Locator(".dashboard-overview")).ToBeVisibleAsync();
            await Expect(Page.Locator(".recent-tickets")).ToBeVisibleAsync();

            var values = new[]
            {
                await DB("SELECT COUNT(*) FROM supporttickets"),
                await DB("SELECT COUNT(*) FROM supporttickets WHERE Status='Open'"),
                await DB("SELECT COUNT(*) FROM supporttickets WHERE Status='In Progress'"),
                await DB("SELECT COUNT(*) FROM supporttickets WHERE Status='Resolved'")
            };

            var cards = Page.Locator(".dashboard-stats .stat-card");
            Assert.That(await cards.CountAsync(), Is.EqualTo(4));

            for (int i = 0; i < values.Length; i++)
                await Expect(cards.Nth(i))
                    .ToContainTextAsync(Convert.ToString(values[i])!);
        }
    }
}
