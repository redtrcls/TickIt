using Microsoft.Playwright;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using MySqlConnector;

namespace TickITTest.Utils
{
    public static class PlaywrightConfig
    {
        private static string _baseUrl = ResolveConfiguredBaseUrl();
        public static string BaseUrl => _baseUrl;

        private static Uri BaseUri => new(BaseUrl);

        private static Process? _application;
        private static readonly StringBuilder _startupOutput = new();
        private static readonly object _databaseCheckLock = new();
        private static Task? _databaseConnectionCheck;

        public static async Task StartApplicationAsync()
        {
            var connectionString = Environment.GetEnvironmentVariable("TICKIT_TEST_DB_CONNECTION");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException(
                    "Set TICKIT_TEST_DB_CONNECTION to an isolated MySQL test database before running the UI tests. " +
                    "The application connection string is intentionally not used for test data.");

            MySqlConnectionStringBuilder parsedConnection;
            try
            {
                parsedConnection = new MySqlConnectionStringBuilder(connectionString);
                connectionString = parsedConnection.ConnectionString;
            }
            catch (ArgumentException ex)
            {
                throw new InvalidOperationException(
                    "TICKIT_TEST_DB_CONNECTION is not a valid MySQL connection string. " +
                    "Use a format such as Server=localhost;Port=3306;Database=tickit_test;User ID=tickit_test;Password=...;",
                    ex);
            }

            if (_application is { HasExited: false })
                return;

            if (await IsApplicationRunningAsync())
                _baseUrl = GetFreeLoopbackBaseUrl();

            Task databaseCheck;
            lock (_databaseCheckLock)
                databaseCheck = _databaseConnectionCheck ??=
                    VerifyTestDatabaseAsync(connectionString, parsedConnection);
            await databaseCheck;

            var projectPath = FindApplicationProject();

            var startInfo = new ProcessStartInfo
            {
                FileName = "dotnet",
                Arguments = $"run --project \"{projectPath}\" --no-launch-profile --urls \"{BaseUrl}\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            // Run the app in Development mode and point it at the TEST database.
            startInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
            startInfo.Environment["ConnectionStrings__DefaultConnection"] = connectionString;

            _startupOutput.Clear();
            _application = Process.Start(startInfo);

            if (_application is null)
                throw new InvalidOperationException("Could not start the TickIT application.");

            _application.OutputDataReceived += (_, e) => AppendStartupOutput(e.Data);
            _application.ErrorDataReceived += (_, e) => AppendStartupOutput(e.Data);
            _application.BeginOutputReadLine();
            _application.BeginErrorReadLine();

            // First start includes a build and database migration, so allow more time.
            var timeout = DateTime.UtcNow.AddSeconds(120);
            while (DateTime.UtcNow < timeout)
            {
                if (_application.HasExited)
                    throw new InvalidOperationException(
                        "The TickIT application stopped while starting. " +
                        "Check the test database connection and MySQL service. " +
                        GetStartupOutput());

                if (await IsApplicationRunningAsync())
                    return;

                await Task.Delay(500);
            }

            StopApplication();
            throw new TimeoutException(
                $"The TickIT application did not start on {BaseUrl} within 120 seconds. {GetStartupOutput()}");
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

        private static string ResolveConfiguredBaseUrl()
        {
            var configuredUrl = Environment.GetEnvironmentVariable("TICKIT_TEST_BASE_URL");
            if (string.IsNullOrWhiteSpace(configuredUrl))
                return "http://localhost:7147";

            if (!Uri.TryCreate(configuredUrl, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                throw new InvalidOperationException(
                    "TICKIT_TEST_BASE_URL must be an absolute http:// or https:// URL.");
            }

            // Never use Visual Studio's development profile ports for tests.
            if (uri.IsLoopback && uri.Port is 5167 or 7047)
                return "http://localhost:7147";

            return configuredUrl.TrimEnd('/');
        }

        private static string GetFreeLoopbackBaseUrl()
        {
            var requestedUri = BaseUri;
            if (!requestedUri.IsLoopback)
                throw new InvalidOperationException(
                    $"A server is already listening at {BaseUrl}. Set TICKIT_TEST_BASE_URL to a free loopback port.");

            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var port = ((IPEndPoint)listener.LocalEndpoint).Port;
            listener.Stop();

            return $"{requestedUri.Scheme}://localhost:{port}";
        }

        private static async Task VerifyTestDatabaseAsync(
            string connectionString,
            MySqlConnectionStringBuilder parsedConnection)
        {
            var probeConnection = new MySqlConnectionStringBuilder(connectionString)
            {
                ConnectionTimeout = 5
            };
            try
            {
                await using var database = new MySqlConnection(probeConnection.ConnectionString);
                await database.OpenAsync();
            }
            catch (MySqlException ex)
            {
                throw new InvalidOperationException(
                    $"Cannot connect to the isolated test database '{parsedConnection.Database}' " +
                    $"at {parsedConnection.Server}:{parsedConnection.Port}. Start MySQL and verify the database and test account.",
                    ex);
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

        private static void AppendStartupOutput(string? line)
        {
            if (string.IsNullOrWhiteSpace(line))
                return;

            lock (_startupOutput)
            {
                _startupOutput.AppendLine(line);
                if (_startupOutput.Length > 8000)
                    _startupOutput.Remove(0, _startupOutput.Length - 8000);
            }
        }

        private static string GetStartupOutput()
        {
            lock (_startupOutput)
                return _startupOutput.Length == 0
                    ? "The application produced no startup output."
                    : "Application output: " + _startupOutput;
        }
    }
}
