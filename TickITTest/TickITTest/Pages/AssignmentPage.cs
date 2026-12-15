using Microsoft.Playwright;
using System.Threading.Tasks;

namespace TickITTest.Pages
{
    public class AssignmentPage
    {
        private readonly IPage _page;

        public AssignmentPage(IPage page)
        {
            _page = page;
        }

        public async Task NavigateAsync()
        {
            await _page.GotoAsync($"{TickITTest.Utils.PlaywrightConfig.BaseUrl}/Admin/Tickets");
        }

        public async Task<bool> IsTicketTableVisibleAsync()
        {
            return await _page.Locator("table").IsVisibleAsync();
        }

        public async Task OpenTicketAsync(int ticketId)
        {
            var row = _page.Locator("tr").Filter(
                new LocatorFilterOptions
                {
                    HasText = $"#{ticketId}"
                });

            await row.Locator(".table-action-button").ClickAsync();
        }

        public async Task SelectTechnicianAsync(int technicianId)
        {
            await _page.Locator("#assignTechnicianSelect")
                .SelectOptionAsync(technicianId.ToString());
        }

        public async Task AssignTechnicianAsync()
        {
            await _page.Locator("#assignTechnicianButton").ClickAsync();
        }

        public async Task<bool> IsAssignmentFormVisibleAsync()
        {
            return await _page.Locator("#assignTechnicianForm").IsVisibleAsync();
        }
    }
}
