using Microsoft.Playwright;
using System.Threading.Tasks;

namespace TickITTest.Pages
{
    public class TicketPage
    {
        private readonly IPage _page;

        public TicketPage(IPage page)
        {
            _page = page;
        }

        public async Task NavigateToDashboardAsync()
        {
            await _page.GotoAsync(
                $"{TickITTest.Utils.PlaywrightConfig.BaseUrl}/Employee/Dashboard"
            );
        }

        public async Task NavigateToSubmitTicketAsync()
        {
            await _page.GotoAsync(
                $"{TickITTest.Utils.PlaywrightConfig.BaseUrl}/Employee/SubmitTicket"
            );
        }

        public async Task NavigateToMyTicketsAsync()
        {
            await _page.GotoAsync(
                $"{TickITTest.Utils.PlaywrightConfig.BaseUrl}/Tickets"
            );
        }

        public async Task<bool> IsDashboardVisibleAsync()
        {
            return await _page.Locator("body").IsVisibleAsync();
        }
    }
}
