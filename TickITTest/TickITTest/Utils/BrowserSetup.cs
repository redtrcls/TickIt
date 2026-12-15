using Microsoft.Playwright;
using NUnit.Framework;
using System.Threading.Tasks;

namespace TickITTest.Utils
{
    public class BrowserSetup
    {
        public static async Task<IPlaywright> StartPlaywrightAsync()
        {
            return await Playwright.CreateAsync();
        }

        public static async Task<IBrowser> StartBrowserAsync(IPlaywright playwright)
        {
            return await playwright.Chromium.LaunchAsync(
                new BrowserTypeLaunchOptions
                {
                    Headless = true
                });
        }
    }
}
