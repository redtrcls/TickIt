
using Microsoft.Playwright;
using NUnit.Framework;
using TickITTest.Pages;
using TickITTest.Utils;
using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace TickITTest.Test
{
    [TestFixture]
    [NonParallelizable]
    public class LoginTests : TestBase
    {
        private LoginPage _loginPage = null!;

        private const string InactiveEmail = "inactive@test.com";
        private const string InactivePassword = "Inactive123!";

        [SetUp]
        public void Setup()
        {
            _loginPage = new LoginPage(Page);
        }

        // TC-01 - LOG-1
        [Test]
        public async Task TC01_LoginPage_ShouldLoadSuccessfully()
        {
            await _loginPage.NavigateAsync();

            Assert.That(await _loginPage.IsLoginPageVisibleAsync(), Is.True);
            Assert.That(await _loginPage.IsPasswordFieldVisibleAsync(), Is.True);
            Assert.That(await _loginPage.IsLoginButtonVisibleAsync(), Is.True);
        }

        // TC-02 - LOG-2, LOG-3
        [Test]
        public async Task TC02_Login_ShouldRejectIncorrectCredentials()
        {
            await LoginAsync("wronguser@test.com", "WrongPassword123!");

            Assert.That(Page.Url, Does.Contain("/Account/Login"));
            Assert.That(await _loginPage.IsLoginErrorVisibleAsync(), Is.True);
        }

        // TC-03 - LOG-4, ADM-14
        [Test]
        public async Task TC03_Login_ShouldRejectInactiveAccount()
        {
            await LoginAsync(InactiveEmail, InactivePassword);

            Assert.That(Page.Url, Does.Contain("/Account/Login"));
        }

        // TC-04 - LOG-5, LOG-6
        [Test]
        public async Task TC04_Login_ShouldRedirectUsersToCorrectDashboards()
        {
            string techEmail = $"tc04_{Guid.NewGuid():N}@test.com";
            const string techPassword = "Technician123!";
            int techId = 0;

            try
            {
                // Admin dashboard
                await LoginAsAdminAsync();

                await Expect(Page).ToHaveURLAsync(
                    new Regex(".*/Admin/Dashboard.*"));

                // Create temporary technician
                await Page.GotoAsync($"{BaseUrl}/Admin/Technicians");

                await Page.Locator(
                    "[data-bs-target='#addTechnicianModal']").ClickAsync();

                await Page.Locator("#employeeFirstName").FillAsync("TC04");
                await Page.Locator("#employeeLastName").FillAsync("Technician");
                await Page.Locator("#technicianEmail").FillAsync(techEmail);
                await Page.Locator("#technicianContact").FillAsync("09123456789");
                await Page.Locator("#technicianPassword").FillAsync(techPassword);

                await Page.Locator(
                    "#addTechnicianModal button[type='submit']").ClickAsync();

                await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

                techId = Convert.ToInt32(await GetValueAsync(
                    @"SELECT TechnicianID
                      FROM technicians t
                      JOIN users u ON u.UserID = t.UserID
                      WHERE u.Email = @email",
                    Param("@email", techEmail)));

                Assert.That(techId, Is.GreaterThan(0),
                    "Temporary technician should be created.");

                // Technician dashboard
                await LoginAsync(techEmail, techPassword);

                await Expect(Page).ToHaveURLAsync(
                    new Regex(".*/Technician/Dashboard.*"));

                // Requester dashboard
                await LoginAsRequesterAsync();

                await Expect(Page).ToHaveURLAsync(
                    new Regex(".*/Employee/Dashboard.*"));
            }
            finally
            {
                if (techId > 0)
                {
                    await ExecuteSqlAsync(
                        "DELETE FROM technicians WHERE TechnicianID=@id",
                        Param("@id", techId));
                }

                await ExecuteSqlAsync(
                    "DELETE FROM users WHERE Email=@email",
                    Param("@email", techEmail));
            }
        }

        // TC-05 - LOG-7, LOG-8
        [Test]
        public async Task TC05_Login_ShouldSupportLogout()
        {
            await LoginAsRequesterAsync();

            await Expect(Page).ToHaveURLAsync(
                new Regex(".*/Employee/Dashboard.*"));

            var logoutButton = Page.Locator(
                "form[action*='Logout'] button, a[href*='Logout']").First;

            await logoutButton.ClickAsync();

            await Expect(Page).ToHaveURLAsync(
                new Regex(".*/(Home/Landing)?$"));
        }
    }
}
