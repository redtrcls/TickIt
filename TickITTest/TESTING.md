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

The tests start TickIT automatically. The default URL is `https://localhost:7047`. To use another port or HTTP, set:

```powershell
$env:TICKIT_TEST_BASE_URL = "http://localhost:5167"
```

The URL must be reachable from the same device running the tests. For HTTPS, trust or ignore the local development certificate as configured by the Playwright tests.

## Run

```powershell
dotnet test .\TickITTest\TickITTest\TickITTest.csproj
```

Each team member needs to configure the two environment variables in their own terminal or Visual Studio test/debug environment. Do not commit passwords or connection strings to source control.