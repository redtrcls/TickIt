using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using MySqlConnector;
using System;
using System.Threading.Tasks;

namespace TickITTest.Utils
{
    public abstract class TestBase : PageTest
    {
        protected static string BaseUrl => PlaywrightConfig.BaseUrl;

        protected const string AdminEmail = "admin@tickit.com";
        protected const string AdminPassword = "Admin@12345";

        protected const string RequesterEmail = "employee@test.com";
        protected const string RequesterPassword = "Employee123!";

        protected const string TechnicianEmail = "technician@test.com";
        protected const string TechnicianPassword = "Tech123!";

        protected readonly DatabaseHelper Db = new();

        public override BrowserNewContextOptions ContextOptions()
        {
            return new BrowserNewContextOptions
            {
                IgnoreHTTPSErrors = true
            };
        }

        [OneTimeSetUp]
        public async Task TestFixtureSetupAsync()
        {
            await PlaywrightConfig.StartApplicationAsync();
            await Db.EnsureTestAccountsAsync();
        }

        [OneTimeTearDown]
        public void TestFixtureTeardown()
        {
            PlaywrightConfig.StopApplication();
        }

        protected async Task LoginAsync(string email, string password)
        {
            await Page.Context.ClearCookiesAsync();

            await Page.GotoAsync($"{BaseUrl}/Account/Login");

            await Page.Locator("input[name='Email']").FillAsync(email);
            await Page.Locator("input[name='Password']").FillAsync(password);

            await Page.Locator("button[type='submit']").ClickAsync();

            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }

        protected async Task LoginAsAdminAsync()
        {
            await LoginAsync(AdminEmail, AdminPassword);
        }

        protected async Task LoginAsRequesterAsync()
        {
            await LoginAsync(RequesterEmail, RequesterPassword);
        }

        protected async Task LoginAsTechnicianAsync()
        {
            await LoginAsync(TechnicianEmail, TechnicianPassword);
        }

        protected async Task OpenAdminPageAsync(string path)
        {
            await LoginAsAdminAsync();
            await Page.GotoAsync($"{BaseUrl}{path}");
        }

        protected async Task<object?> GetValueAsync(
            string sql, params MySqlParameter[] parameters)
        {
            return await Db.ExecuteScalarAsync(sql, parameters);
        }

        protected async Task<int> ExecuteSqlAsync(
            string sql, params MySqlParameter[] parameters)
        {
            return await Db.ExecuteAsync(sql, parameters);
        }

        protected static MySqlParameter Param(string name, object? value)
        {
            return DatabaseHelper.P(name, value);
        }
    }
}