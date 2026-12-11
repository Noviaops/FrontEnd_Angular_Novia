# PHASE 20 — Test Results

## Executed validation

### Backend build

- Command: `dotnet build backend/BORahaeHub.API/BORahaeHub.API.csproj --no-incremental`
- Result: Passed
- Warnings: 0
- Errors: 0

### Backend tests

- Command: `dotnet test tests/BORahaeHub.API.Tests/BORahaeHub.API.Tests.csproj --no-restore`
- Result: Passed
- Total: 12
- Passed: 12
- Failed: 0

Tests include permission checks, PPN calculations, successful multi-item persistence, insufficient-stock rollback, invalid-product rollback, and concurrent stock purchase.

### Angular typecheck

- Command: `npx tsc --noEmit -p tsconfig.app.json`
- Result: Passed

### Angular tests

- Command: `npm test -- --watch=false`
- Result: Passed
- Test files: 1
- Tests: 3

### Angular production build

- Command: `npm run build`
- Result: Passed
- Initial bundle: 711.62 kB
- Configured warning: 700 kB
- Actual over-budget: 11.62 kB
- No build errors

## Live API tests

- SQL Server health: connected
- JWT login: passed
- Unauthorized sale: HTTP 401
- Paged Sales response: returned `items`, `total`, `page`, `perPage`, and `lastPage`
- Live sorting: passed with `sort=total&sortDirection=desc`
- Live multi-item sale: subtotal Rp1,900,000, PPN Rp47,500, total Rp1,947,500
- Bulk deletion: passed and returned deleted count

## Concurrency test

- Environment: isolated SQL Server database on local SQL Express
- Controlled stock: 1 unit
- Concurrent purchases: 2
- Successes: 1
- Safely rejected/failed: 1
- Final stock: 0
- Final sales: 1
- Overselling: prevented

The test executed a real SQL Server deadlock, which was handled safely. The isolated test databases were deleted after execution.
