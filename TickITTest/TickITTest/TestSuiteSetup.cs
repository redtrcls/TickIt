using NUnit.Framework;
using TickITTest.Utils;

namespace TickITTest;

[SetUpFixture]
public sealed class TestSuiteSetup
{
    private readonly DatabaseHelper _database = new();

    [OneTimeSetUp]
    public async Task StartApplicationForSuiteAsync()
    {
        await PlaywrightConfig.StartApplicationAsync();

        try
        {
            await _database.EnsureTestAccountsAsync();
        }
        catch
        {
            PlaywrightConfig.StopApplication();
            throw;
        }
    }

    [OneTimeTearDown]
    public void StopApplicationAfterSuite()
    {
        PlaywrightConfig.StopApplication();
    }
}
