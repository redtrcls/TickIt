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
            _application = Process.Start(new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"run --project \"{projectPath}\" --no-launch-profile --urls \"{BaseUrl}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            });

            if (_application is null)
                throw new InvalidOperationException("Could not start the TickIT application.");

            var timeout = DateTime.UtcNow.AddSeconds(30);
            while (DateTime.UtcNow < timeout)
            {
                if (_application.HasExited)
                {
                    var error = await _application.StandardError.ReadToEndAsync();
                    throw new InvalidOperationException($"The TickIT application stopped while starting. {error}");
                }

                if (await IsApplicationRunningAsync())
                    return;

                await Task.Delay(250);
            }

            throw new TimeoutException($"The TickIT application did not start on {BaseUrl} within 30 seconds.");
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
