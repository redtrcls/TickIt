using Microsoft.Playwright;
using System.Threading.Tasks;

namespace TickITTest.Pages
{
    public class LoginPage
    {
        private readonly IPage _page;

        public LoginPage(IPage page)
        {
            _page = page;
        }

        public async Task NavigateAsync()
        {
            await _page.GotoAsync($"{TickITTest.Utils.PlaywrightConfig.BaseUrl}/Account/Login");
        }

        public async Task LoginAsync(string email, string password)
        {
            await _page.Locator("input[name='Email']").FillAsync(email);
            await _page.Locator("input[name='Password']").FillAsync(password);
            await _page.Locator("button[type='submit']").ClickAsync();
        }

        public async Task<bool> IsLoginPageVisibleAsync()
        {
            return await _page.Locator("input[name='Email']").IsVisibleAsync();
        }

        public async Task<bool> IsPasswordFieldVisibleAsync()
        {
            return await _page.Locator("input[name='Password']").IsVisibleAsync();
        }

        public async Task<bool> IsRememberMeVisibleAsync()
        {
            return await _page.Locator("input[name='RememberMe']").IsVisibleAsync();
        }

        public async Task<bool> IsLoginErrorVisibleAsync()
        {
            return await _page.Locator(".error-message").IsVisibleAsync();
        }

        public async Task<bool> IsLoginButtonVisibleAsync()
        {
            return await _page.Locator("button[type='submit']").IsVisibleAsync();
        }
    }
}
