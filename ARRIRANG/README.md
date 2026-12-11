# BORahae Hub

BORahae Hub is an Angular 21 standalone application using AdminLTE 4 and Bootstrap Icons. API mode uses the ASP.NET Core 10 Web API, JWT authentication, and SQL Server. Demo mode stores its sample CRUD data in browser `localStorage`.

## Requirements

- Windows PowerShell
- .NET 10 SDK
- Node.js compatible with Angular 21 and npm
- SQL Server Express with the `SQLEXPRESS` instance, or an equivalent SQL Server configured through `ConnectionStrings:Default`

The checked-in Development connection string targets `.\SQLEXPRESS` and database `BORahaeHub`. Check the service before starting the API:

```powershell
Get-Service -Name 'MSSQL$SQLEXPRESS'
```

If SQL Server is stopped, start it using SQL Server Configuration Manager or an administrator account. The application does not delete or recreate an existing database.

## Run order

1. Confirm SQL Server Express is running with `Get-Service -Name 'MSSQL$SQLEXPRESS'`.
2. From the workspace root, run the local setup script:

   ```powershell
   .\setup-borahae.ps1
   ```

   The script checks the API project's `UserSecretsId`, generates a random 48-byte JWT key, prompts locally for an Admin email and hidden password, and prompts for a shared hidden password for sample customer accounts. It verifies that the required keys were stored and never prints their values. If any target User Secrets already exist, it lists only the key names and asks before overwriting; declining preserves existing values and only missing keys are added. Both passwords must be at least 12 characters and include uppercase, lowercase, digit, and non-alphanumeric characters.

   The script does not create an account. Development startup creates the configured Admin only if that email is not already in the database. Existing users are never deleted, have their password reset, or have their role changed by the seeder. If the configured email already belongs to a non-Admin or inactive user, startup stops with an explanation instead of changing that account.

3. In a terminal, start the backend:

   ```powershell
   Set-Location backend\BORahaeHub.API
   dotnet run --urls http://localhost:5080
   ```

   The `http` launch profile sets `ASPNETCORE_ENVIRONMENT=Development`. Startup applies EF Core migrations and idempotently seeds roles, permissions, and menu data. The API reads secrets through the API project's User Secrets configuration.

4. In another terminal, check the backend and database:

   ```powershell
   Invoke-RestMethod http://localhost:5080/api/health
   ```

   A healthy response is `{ "status": "ok", "database": "connected" }`. If the running API cannot reach SQL Server, it returns HTTP 503 with `{ "status": "degraded", "database": "unavailable" }`. The health response does not expose connection details.

5. From the workspace root, install frontend dependencies if needed and start Angular with the Development proxy:

   ```powershell
   npm.cmd install
   npm.cmd start -- --configuration development
   ```

   If Angular is already running, stop it with `Ctrl+C` in its existing terminal first. The proxy in `proxy.conf.json` forwards `/api` to `http://localhost:5080`; do not change the backend port or Windows Execution Policy.

6. Open `http://localhost:4200/login` in a browser. The first login uses the Admin email and password entered locally in the setup script. Login issues an access token; the refresh token is an HttpOnly cookie.

7. Optionally verify the same health endpoint through Angular:

   ```powershell
   Invoke-RestMethod http://localhost:4200/api/health
   ```

   It should return the backend health JSON. If the Angular app's HTML is returned instead, stop the old dev server and restart it with `--configuration development`. If the proxy reports a connection error, ensure the backend is listening on port 5080.

Do not put secrets in `appsettings*.json`, source control, screenshots, or chat. Do not print the User Secrets store when collecting diagnostics. Configure a separate secure JWT key and database connection for Production; Development User Secrets are not used in Production.

The seeded Admin is created only if that email does not already exist. Seeding does not reset an existing user's password or elevate an existing user's role. Configure `Jwt:Key` through a secure environment variable in Production; configure the Production database connection separately. Development User Secrets are not used in Production.

## Run the backend, migrations, and seeding

## Migrations and seeding

In Development, `dotnet run` applies EF Core migrations before serving requests and idempotently seeds roles, permissions, menu hierarchy, eight sample Viewer customer accounts, and sixteen paid sample orders linked to those customers. Sample orders update inventory through the same sale service used by customer orders. The shared sample-account password is stored as `SeedDemoUsers:Password` in User Secrets; existing account passwords are never reset by seeding. The API creates the configured Admin only when the email is not already present. No separate migration command is needed for this workflow. If startup reports a database initialization failure, verify that SQL Server is running and `ConnectionStrings:Default` is valid. Startup configuration errors name missing keys but never show their values.

## Build checks

```powershell
dotnet build backend\BORahaeHub.API\BORahaeHub.API.csproj
npm.cmd run build
npm.cmd test
dotnet test tests\BORahaeHub.API.Tests\BORahaeHub.API.Tests.csproj
```

The Angular production initial bundle currently emits a budget warning; it is not suppressed by changing the configured budget.

## Authentication and authorization

The access token is kept in memory in the Angular app. The refresh token is an HttpOnly cookie and is rotated on refresh. Each access token is bound to its refresh-token session, so logout revokes that session immediately. Deactivated users cannot use access or refresh tokens; role and role-permission changes revoke affected sessions and require sign-in again.

Admin is the Super Admin role and always receives every permission. Its permissions cannot be removed through the role-management API. Editor and Viewer access is enforced by both route/UI checks and API authorization policies; API authorization remains the source of truth.

## Automated API integration checks

Start SQL Server Express and the API as described above, then run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File tests\api-integration.tests.ps1
```

The script reads the Development Admin credentials from local User Secrets without printing them. It checks login, refresh, logout, role-based access, menu retrieval, product/sale CRUD, dashboard data, and session revocation. Temporary products and sales are deleted; temporary test users are deactivated and remain in the local Development database. Do not point this script at Production.

## Demo mode

To run without the backend, set both `dataSource` and `menuSource` to `'demo'` in `src\environments\environment.ts`. Demo CRUD data is stored in browser `localStorage` and is not transferred to SQL Server when switching to API mode. API mode does not silently substitute demo records when a request fails. Dashboard news and community events remain labeled sample content because no corresponding backend endpoints exist. BTS profiles and album records in API mode come from the database; an empty response means those records still need to be added.

Authenticated Viewer accounts can place merchandise orders from the Products page. Orders are created as Pending through `POST /api/orders`, use the signed-in user's name, and update SQL Server inventory. Viewers can review their own orders in Sales History. Admin and Editor accounts continue to manage products and sales through the existing administration flows.

Development sample customer accounts use the shared password entered by `setup-borahae.ps1`. Emails are `sinta.maharani@example.com`, `dimas.pratama@example.com`, `ayu.larasati@example.com`, `nanda.putri@example.com`, `rafi.hidayat@example.com`, `keisha.amalia@example.com`, `bima.saputra@example.com`, and `citra.wulandari@example.com`. These accounts and their sample orders are created only in Development.

## Production notes

Production must provide its own secure JWT key and SQL Server connection string, serve the API over HTTPS, and apply migrations through the deployment process. The Angular Development proxy is not a Production reverse proxy.
