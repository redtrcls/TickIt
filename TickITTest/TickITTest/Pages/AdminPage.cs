
using Microsoft.Playwright;

namespace TickITTest.Pages
{
    public class AdminPage
    {
        private readonly IPage _page;
        private readonly string _baseUrl;

        public AdminPage(IPage page, string? baseUrl = null)
        {
            _page = page;
            _baseUrl = (baseUrl ?? TickITTest.Utils.PlaywrightConfig.BaseUrl).TrimEnd('/');
        }

        // Navigation
        public async Task GoToDashboardAsync() =>
            await _page.GotoAsync($"{_baseUrl}/Admin/Dashboard");

        public async Task GoToProfileAsync() =>
            await _page.GotoAsync($"{_baseUrl}/Admin/Profile");

        public async Task GoToEmployeesAsync() =>
            await _page.GotoAsync($"{_baseUrl}/Admin/Employees");

        public async Task GoToTechniciansAsync() =>
            await _page.GotoAsync($"{_baseUrl}/Admin/Technicians");

        public async Task GoToCategoriesAsync() =>
            await _page.GotoAsync($"{_baseUrl}/Admin/Categories");

        public async Task GoToTicketsAsync() =>
            await _page.GotoAsync($"{_baseUrl}/Admin/Tickets");

        // Dashboard
        public ILocator StatCards => _page.Locator(".stat-card");
        public ILocator StatusItems => _page.Locator(".status-item");
        public ILocator RecentTickets => _page.Locator(".recent-tickets .admin-table");

        // Profile
        public ILocator ProfileCard => _page.Locator(".admin-profile-card");
        public ILocator ProfileItems => _page.Locator(".admin-profile-item");

        // Employees
        public ILocator EmployeeTable => _page.Locator(".admin-table");
        public ILocator AddEmployeeButton => _page.Locator(".add-user-button");
        public ILocator AddEmployeeModal => _page.Locator("#addEmployeeModal");
        public ILocator EditEmployeeModal => _page.Locator("#editEmployeeModal");

        public ILocator EmployeeFirstName => _page.Locator("#employeeFirstName");
        public ILocator EmployeeLastName => _page.Locator("#employeeLastName");
        public ILocator EmployeeEmail => _page.Locator("#employeeEmail");
        public ILocator EmployeeContact => _page.Locator("#employeeContact");
        public ILocator EmployeeDepartment => _page.Locator("#employeeDepartment");
        public ILocator EmployeePassword => _page.Locator("#employeePassword");
        public ILocator EmployeeStatus => _page.Locator("#employeeStatus");

        public ILocator EditEmployeeId => _page.Locator("#editEmployeeId");
        public ILocator EditEmployeeStatus => _page.Locator("#editEmployeeStatus");
        public ILocator EditEmployeePassword => _page.Locator("#editEmployeePassword");

        // Technicians
        public ILocator TechnicianTable => _page.Locator(".admin-table");
        public ILocator AddTechnicianButton => _page.Locator(".add-user-button");
        public ILocator AddTechnicianModal => _page.Locator("#addTechnicianModal");
        public ILocator EditTechnicianModal => _page.Locator("#editTechnicianModal");

        public ILocator TechnicianEmail => _page.Locator("#technicianEmail");
        public ILocator TechnicianContact => _page.Locator("#technicianContact");
        public ILocator TechnicianPassword => _page.Locator("#technicianPassword");
        public ILocator TechnicianStatus => _page.Locator("#technicianStatus");

        public ILocator EditTechnicianId => _page.Locator("#editTechnicianId");
        public ILocator EditTechnicianPassword => _page.Locator("#editTechnicianPassword");
        public ILocator TerminateTechnicianButton => _page.Locator("#editTechnicianTerminate");
        public ILocator ReactivateTechnicianButton => _page.Locator("#editTechnicianReactivate");

        // Categories
        public ILocator CategoryTable => _page.Locator(".admin-table");
        public ILocator AddCategoryButton => _page.Locator(".add-user-button");
        public ILocator AddCategoryModal => _page.Locator("#addCategoryModal");
        public ILocator CategoryName => _page.Locator("#categoryName");
        public ILocator CategoryDescription => _page.Locator("#description");
        public ILocator CategoryStatus => _page.Locator("#status");

        public ILocator RemoveCategoryId => _page.Locator("#removeCategoryId");
        public ILocator RemoveCategoryName => _page.Locator("#removeCategoryName");
        public ILocator RemoveCategoryModal => _page.Locator("#removeCategoryModal");

        // General alerts
        public ILocator SuccessAlert => _page.Locator(
            ".admin-alert-success, #successAlert");

        public ILocator ErrorAlert => _page.Locator(
            ".admin-alert-error, .alert-danger");

        // General page helpers
        public ILocator PageHeading => _page.Locator("h1, h2").First;
        public ILocator AdminTableRows => _page.Locator(".admin-table tbody tr");
    }
}