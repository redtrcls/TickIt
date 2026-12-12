using System.Text.RegularExpressions;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace TickIT.Tests
{
    /// </summary>
    [Parallelizable(ParallelScope.Self)]
    [TestFixture]
    public class SupportTicketTests : PageTest
    {
        private static readonly string BaseUrl =
            Environment.GetEnvironmentVariable("TICKIT_BASE_URL") ?? "http://localhost:5167";

        private string CreateUrl => $"{BaseUrl}/Tickets/Create";

        // Unique subject per run so we can find "our" row among older tickets.
        private static string UniqueSubject(string prefix = "PW test") =>
            $"{prefix} {Guid.NewGuid():N}"[..Math.Min(100, prefix.Length + 9)];

        [SetUp]
        public async Task GoToCreatePage()
        {
            await Page.GotoAsync(CreateUrl);
        }

        [Test]
        public async Task CreatePage_Loads_WithExpectedFields()
        {
            await Expect(Page).ToHaveTitleAsync(new Regex("Create Ticket"));
            await Expect(Page.Locator("#Subject")).ToBeVisibleAsync();
            await Expect(Page.Locator("#CategoryID")).ToBeVisibleAsync();
            await Expect(Page.Locator("#Priority")).ToBeVisibleAsync();
            await Expect(Page.Locator("#Description")).ToBeVisibleAsync();
        }

        [Test]
        public async Task CategoryDropdown_IsPopulatedFromDatabase()
        {
            // placeholder + at least the 5 seeded categories
            var options = Page.Locator("#CategoryID option");
            Assert.That(await options.CountAsync(), Is.GreaterThanOrEqualTo(6));

            var texts = await options.AllInnerTextsAsync();
            Assert.That(texts, Does.Contain("Hardware"));
            Assert.That(texts, Does.Contain("Network"));
        }

        [Test]
        public async Task SubmitValidTicket_RedirectsToMyTickets_AndShowsNewRow()
        {
            var subject = UniqueSubject();

            await Page.FillAsync("#Subject", subject);
            await Page.SelectOptionAsync("#CategoryID", new SelectOptionValue { Label = "Hardware" });
            await Page.SelectOptionAsync("#Priority", "High");
            await Page.FillAsync("#Description", "Laptop will not power on after the latest update.");

            await Page.ClickAsync("button[type=submit]");

            await Expect(Page).ToHaveURLAsync(new Regex("/Tickets(/Index)?/?$"));
            await Expect(Page.Locator("#successMessage")).ToContainTextAsync("was submitted");

            var row = Page.Locator("#ticketsTable tbody tr", new() { HasText = subject });
            await Expect(row).ToHaveCountAsync(1);
            await Expect(row).ToContainTextAsync("Hardware");
            await Expect(row).ToContainTextAsync("High");
            await Expect(row).ToContainTextAsync("open"); // default Status in SupportTicket
        }

        [Test]
        public async Task SubmitEmptyForm_StaysOnPage_AndShowsValidationErrors()
        {
            await Page.ClickAsync("button[type=submit]");

            await Expect(Page).ToHaveURLAsync(new Regex("/Tickets/Create"));
            await Expect(Page.Locator("[data-valmsg-for=Subject]")).Not.ToBeEmptyAsync();
            await Expect(Page.Locator("[data-valmsg-for=CategoryID]")).Not.ToBeEmptyAsync();
            await Expect(Page.Locator("[data-valmsg-for=Priority]")).Not.ToBeEmptyAsync();
            await Expect(Page.Locator("[data-valmsg-for=Description]")).Not.ToBeEmptyAsync();
        }

        [Test]
        public async Task SubmitWithMissingCategory_KeepsEnteredValues()
        {
            var subject = UniqueSubject("Keep values");

            await Page.FillAsync("#Subject", subject);
            await Page.SelectOptionAsync("#Priority", "Low");
            await Page.FillAsync("#Description", "Some details");
            await Page.ClickAsync("button[type=submit]");

            await Expect(Page.Locator("[data-valmsg-for=CategoryID]")).Not.ToBeEmptyAsync();
            await Expect(Page.Locator("#Subject")).ToHaveValueAsync(subject);
            await Expect(Page.Locator("#Priority")).ToHaveValueAsync("Low");
        }

        [Test]
        public async Task Subject_IsLimitedTo100Characters()
        {
            await Page.FillAsync("#Subject", new string('a', 150));
            var value = await Page.InputValueAsync("#Subject");
            Assert.That(value.Length, Is.LessThanOrEqualTo(100));
        }

        [Test]
        public async Task Description_IsLimitedTo1000Characters()
        {
            await Page.FillAsync("#Description", new string('b', 1200));
            var value = await Page.InputValueAsync("#Description");
            Assert.That(value.Length, Is.LessThanOrEqualTo(1000));
        }

        [Test]
        public async Task TamperedPriority_IsRejectedByServer()
        {
            await Page.FillAsync("#Subject", UniqueSubject("Tamper"));
            await Page.SelectOptionAsync("#CategoryID", new SelectOptionValue { Label = "Software" });
            await Page.FillAsync("#Description", "Tamper test");

            // Inject an option the UI never offers, then select it.
            await Page.EvaluateAsync(@"() => {
                const sel = document.querySelector('#Priority');
                sel.add(new Option('Critical', 'Critical'));
                sel.value = 'Critical';
            }");
            await Page.ClickAsync("button[type=submit]");

            await Expect(Page).ToHaveURLAsync(new Regex("/Tickets/Create"));
            await Expect(Page.Locator("[data-valmsg-for=Priority]")).ToContainTextAsync("Invalid priority");
        }

        [Test]
        public async Task SubmittedTicket_AppearsInMyTickets_WithCorrectCounts()
        {
            await Page.GotoAsync($"{BaseUrl}/Tickets/Index");
            var before = int.Parse(
                (await Page.Locator(".summary-card h2").First.InnerTextAsync()).Trim());

            await Page.GotoAsync(CreateUrl);
            await Page.FillAsync("#Subject", UniqueSubject("Count"));
            await Page.SelectOptionAsync("#CategoryID", new SelectOptionValue { Label = "Network" });
            await Page.SelectOptionAsync("#Priority", "Medium");
            await Page.FillAsync("#Description", "Wi-Fi drops every few minutes.");
            await Page.ClickAsync("button[type=submit]");

            await Expect(Page.Locator(".summary-card h2").First).ToHaveTextAsync((before + 1).ToString());
        }

        [Test]
        public async Task CancelButton_ReturnsToMyTickets()
        {
            await Page.ClickAsync("a.cancel-button");
            await Expect(Page).ToHaveURLAsync(new Regex("/Tickets/Index"));
        }
    }
}
