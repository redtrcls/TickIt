using Microsoft.Playwright;
using System.Diagnostics;
using System.Net.Sockets;

namespace TickITTest.Utils
{
    public static class PlaywrightConfig
    {
        public static string BaseUrl =>
            Environment.GetEnvironmentVariable("TICKIT_TEST_BASE_URL")?.TrimEnd('/')
            ?? "https://localhost:7047";

        private static Uri BaseUri => new(BaseUrl);

        private static Process? _application;

        public static async Task StartApplicationAsync()
        {
            if (await IsApplicationRunningAsync())
                return;

            var projectPath = FindApplicationProject();

            var startInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"run --project \"{projectPath}\" --no-launch-profile --urls \"{BaseUrl}\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };

            // Run the app in Development mode and point it at the TEST database.
            startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
            var testConnection = Environment.GetEnvironmentVariable("TICKIT_TEST_DB_CONNECTION");
            if (!string.IsNullOrWhiteSpace(testConnection))
                startInfo.Environment["ConnectionStrings__DefaultConnection"] = testConnection;

            _application = Process.Start(startInfo);

            if (_application is null)
                throw new InvalidOperationException("Could not start the TickIT application.");

            // First start includes a build and database migration, so allow more time.
            var timeout = DateTime.UtcNow.AddSeconds(120);
            while (DateTime.UtcNow < timeout)
            {
                if (_application.HasExited)
                    throw new InvalidOperationException(
                        "The TickIT application stopped while starting. Check the connection string and that MySQL is running.");

                if (await IsApplicationRunningAsync())
                    return;

                await Task.Delay(500);
            }

            throw new TimeoutException($"The TickIT application did not start on {BaseUrl} within 120 seconds.");
        }

        public static void StopApplication()
        {
            if (_application is { HasExited: false })
                _application.Kill(entireProcessTree: true);

            _application?.Dispose();
            _application = null;
        }

        private static async Task<bool> IsApplicationRunningAsync()
        {
            try
            {
                using var client = new TcpClient();
                await client.ConnectAsync(BaseUri.Host, BaseUri.Port);
                return true;
            }
            catch (SocketException)
            {
                return false;
            }
        }

        private static string FindApplicationProject()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory is not null)
            {
                var projectPath = Path.Combine(directory.FullName, "TickIT", "TickIT.csproj");
                if (File.Exists(projectPath))
                    return projectPath;

                directory = directory.Parent;
            }

            throw new FileNotFoundException("Could not locate TickIT/TickIT.csproj.");
        }
    }
}