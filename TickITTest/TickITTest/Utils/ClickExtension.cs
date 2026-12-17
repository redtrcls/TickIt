using Microsoft.Playwright;
using System.Threading.Tasks;

namespace TickITTest.Utils
{
    public static class ClickExtensions
    {
        // Click something that submits a form, then wait for the page that comes back.
        public static async Task ClickAndWaitForPageAsync(this ILocator locator)
        {
            var page = locator.Page;

            await page.RunAndWaitForResponseAsync(
                () => locator.ClickAsync(),
                r => r.Request.IsNavigationRequest
                     && r.Frame == page.MainFrame
                     && (r.Status < 300 || r.Status >= 400));

            await page.WaitForLoadStateAsync(LoadState.Load);
        }
    }
}