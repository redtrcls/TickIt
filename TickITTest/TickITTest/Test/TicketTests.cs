
using Microsoft.Playwright;
using NUnit.Framework;
using TickITTest.Utils;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace TickITTest.Test
{
    [TestFixture]
    [NonParallelizable]
    public class TicketTests : TestBase
    {
        [SetUp]
        public async Task Setup()
        {
            await LoginAsRequesterAsync();

            Assert.That(
                Page.Url,
                Does.Contain("/Employee/Dashboard"));
        }

        private async Task SubmitTicketAsync(string subject)
        {
            await Page.GotoAsync($"{BaseUrl}/Employee/Dashboard");

            await Page.Locator(
                "[data-bs-target='#submitTicketModal']").ClickAsync();

            await Page.Locator("#modalSubject").FillAsync(subject);
            await Page.Locator("#modalCategoryId").SelectOptionAsync("1");
            await Page.Locator("#modalPriority").SelectOptionAsync("Medium");

            await Page.Locator("#modalDescription")
                .FillAsync("Testing ticket functionality.");

            await Page.Locator(
                "#submitTicketModal button[type='submit']").ClickAsync();

            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }

        private async Task<ILocator> FindTicketAsync(string subject)
        {
            await Page.GotoAsync($"{BaseUrl}/Employee/Dashboard");

            return Page.Locator("tr")
                .Filter(new() { HasText = subject });
        }

        private async Task<string> GetTicketIdAsync(string subject)
        {
            var row = await FindTicketAsync(subject);

            string idText = await row.Locator("td")
                .First.InnerTextAsync();

            return new string(idText.Where(char.IsDigit).ToArray());
        }

        // TC-06 - TKT-1, TKT-3, TKT-5, TKT-6
        [Test]
        public async Task TC06_Requester_CanSubmitTicketWithCorrectDetails()
        {
            string subject = "TC06 " + Guid.NewGuid();

            await SubmitTicketAsync(subject);

            var row = await FindTicketAsync(subject);

            Assert.That(await row.CountAsync(), Is.EqualTo(1));

            string ticketId = await GetTicketIdAsync(subject);
            Assert.That(ticketId, Is.Not.Empty);

            Assert.That(
                await row.InnerTextAsync(),
                Does.Contain("Open"));

            string date = await row.Locator("td")
                .Nth(5).InnerTextAsync();

            Assert.That(DateTime.TryParse(date, out _), Is.True);
        }

        // TC-07 - TKT-2, TKT-4
        [Test]
        public async Task TC07_TicketForm_ShouldValidateRequiredFieldsAndPriority()
        {
            await Page.GotoAsync($"{BaseUrl}/Employee/Dashboard");

            await Page.Locator(
                "[data-bs-target='#submitTicketModal']").ClickAsync();

            foreach (string field in new[]
            {
                "#modalSubject",
                "#modalCategoryId",
                "#modalPriority",
                "#modalDescription"
            })
            {
                Assert.That(
                    await Page.Locator(field).GetAttributeAsync("required"),
                    Is.Not.Null);
            }

            var options = await Page
                .Locator("#modalPriority option")
                .AllTextContentsAsync();

            Assert.That(options, Does.Contain("Low"));
            Assert.That(options, Does.Contain("Medium"));
            Assert.That(options, Does.Contain("High"));
        }

        // TC-08 - TKT-7, TKT-8
        [Test]
        public async Task TC08_Requester_CanViewOwnTicketsAndDetails()
        {
            string subject = "TC08 " + Guid.NewGuid();

            await SubmitTicketAsync(subject);

            var row = await FindTicketAsync(subject);

            Assert.That(await row.CountAsync(), Is.EqualTo(1));

            await Page.GotoAsync($"{BaseUrl}/Tickets/Index");

            Assert.That(
                await Page.Locator("body").InnerTextAsync(),
                Does.Contain(subject));

            row = Page.Locator("tr")
                .Filter(new() { HasText = subject });

            await row.Locator("a.btn-view-ticket").ClickAsync();

            Assert.That(
                Page.Url,
                Does.Contain("/Employee/TicketDetails/"));

            Assert.That(
                await Page.Locator("body").InnerTextAsync(),
                Does.Contain(subject));
        }

        // TC-09 - TKT-9, TKT-10
        [Test]
        public async Task TC09_Requester_CanEditOpenUnassignedTicket()
        {
            string subject = "TC09 " + Guid.NewGuid();

            await SubmitTicketAsync(subject);

            string ticketId = await GetTicketIdAsync(subject);
            Assert.That(ticketId, Is.Not.Empty);

            await Page.GotoAsync(
                $"{BaseUrl}/Employee/EditTicket/{ticketId}");

            Assert.That(
                Page.Url,
                Does.Contain("/Employee/EditTicket/"));

            await Page.Locator("input[name='subject']")
                .FillAsync(subject + " Updated");

            await Page.Locator("textarea[name='description']")
                .FillAsync("Updated ticket description.");

            await Page.Locator("form.ticket-form button[type='submit']").ClickAsync();

            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            Assert.That(
                Page.Url,
                Does.Contain("/Employee/TicketDetails/"));

            Assert.That(
                await Page.Locator("body").InnerTextAsync(),
                Does.Contain(subject + " Updated"));
        }
    }
}