# Running TickITTest on another device

## Prerequisites

Install the matching .NET SDK for the solution (`net10.0`), MySQL 8+, and the Playwright browser used by the tests.

From the repository root, install Playwright once after restoring packages:

```powershell
dotnet restore
dotnet build
powershell -ExecutionPolicy Bypass -File .\TickITTest\TickITTest\bin\Debug\net10.0\playwright.ps1 install chromium
```

## Database

Create a separate database for automated tests. Do not point tests at a shared or production database because the tests create and delete records.

Set the connection string in the terminal before running tests:

```powershell
$env:TICKIT_TEST_DB_CONNECTION = "Server=localhost;Port=3306;Database=tickit_test;User ID=tickit_test;Password=change-me;"
```

The account must be able to create and modify tables. The application applies EF Core migrations when it starts, so the database itself may initially be empty.

## Application URL

The tests start one TickIT process for the whole test run. The default URL is `http://localhost:7147`, separate from the development launch profile and independent of a local HTTPS certificate. If that port is occupied, the harness selects a free loopback port rather than attaching to the existing server. To request another URL, set:

```powershell
$env:TICKIT_TEST_BASE_URL = "http://localhost:5167"
```

The URL must be reachable from the same device running the tests. The harness always starts its own application process with the test database connection.
The app's Visual Studio launch-profile ports (`http://localhost:5167` and `https://localhost:7047`) are reserved; if either is configured as the test URL, the harness uses the dedicated `http://localhost:7147` test URL instead.

## Run

```powershell
dotnet test .\TickITTest\TickITTest\TickITTest.csproj
```

Each team member needs to configure the two environment variables in their own terminal or Visual Studio test/debug environment. Do not commit passwords or connection strings to source control.
