using Microsoft.Playwright;
using System.Threading.Tasks;

namespace TickITTest.Pages
{
    public class TechnicianPage
    {
        private readonly IPage _page;

        public TechnicianPage(IPage page)
        {
            _page = page;
        }

        public Task GoToAdminTechniciansAsync() =>
            _page.GotoAsync($"{TickITTest.Utils.PlaywrightConfig.BaseUrl}/Admin/Technicians");

        public Task GoToAvailabilityAsync() =>
            _page.GotoAsync($"{TickITTest.Utils.PlaywrightConfig.BaseUrl}/Technician/Availability");

        public Task GoToAssignedTicketsAsync() =>
            _page.GotoAsync($"{TickITTest.Utils.PlaywrightConfig.BaseUrl}/Technician/AssignedTickets");

        public Task OpenAddTechnicianAsync() =>
            _page.Locator("[data-bs-target='#addTechnicianModal']").ClickAsync();

        public Task<bool> IsTechnicianTableVisibleAsync() =>
            _page.Locator("table").IsVisibleAsync();

        public Task<int> GetAvailabilityOptionCountAsync() =>
            _page.Locator("input[name='availability']").CountAsync();
    }
}