# PHASE 20 — Baseline Engineering Audit

## Mandatory baseline report

### Architecture

- Backend: ASP.NET Core 10 Web API, Entity Framework Core, SQL Server, ASP.NET Identity, JWT bearer tokens.
- Frontend: Angular 21 standalone components, reactive forms, signals, Bootstrap/AdminLTE styles.
- API: `/api/sales` uses JWT and permission policies. Sales also uses viewer-specific `/api/orders`.
- Persistence: SQL Server database `BORahaeHub` on the configured SQL Express instance.

### Sales API baseline

- `GET /api/sales` loaded and returned the complete filtered dataset.
- Search, status, and date filtering existed.
- Sorting was implemented only in Angular after receiving all rows.
- Pagination was implemented only in Angular after receiving all rows.
- No `page`, `perPage`, `total`, `lastPage`, or server sort contract existed.

### Transaction baseline

- Sale creation and update begin a serializable database transaction.
- Creation supports a legacy single item or a backend `items` array.
- The service validates product existence, quantity, stock, and inactive products.
- Unit price and subtotal are snapshots in `SaleItem`.
- PPN is 2.5% of combined item subtotal.
- Update restores old stock, removes old items, then deducts the replacement stock.
- Delete and bulk delete restore stock and remove sale records.
- Serializable transactions and EF change tracking provide the concurrency/rollback design.

### Baseline limitation

- The browser form contains one category, product, and quantity control only.
- Duplicate product rows are not applicable because only one row exists.
- The Angular service converts paginated APIs to arrays and must be changed.
- The API has no dedicated integration-test database fixture.
- Existing tests cover PPN and permission handlers but not database rollback or concurrency.

### Frontend baseline

- Angular production bundle: 711.62 kB initial, with a 700 kB warning.
- Existing dependencies are direct; no explicit large chart or UI library beyond Angular/AdminLTE/Bootstrap Icons.
- Lazy loading is used for route components.
- Responsive breakpoints exist at 991.98 px and 767.98 px.
- Sales tables use `.table-responsive`, but modal rows and 320 px-specific overflow require live verification.

## Phase 20 implementation

### Server pagination

- Added `PagedResultDto<T>` with `Items`, `Total`, `Page`, `PerPage`, and `LastPage`.
- Added optional API query parameters: `page`, `perPage`, `sort`, and `sortDirection`.
- Preserved `search`, `status`, `from`, and `to`.
- Page is clamped to at least 1 and to the final page.
- Per-page is clamped to 1–100.
- Sort columns are allowlisted.
- Legacy `GET /api/sales` behavior remains unchanged when pagination parameters are omitted.
- Angular Sales and Sales History consume the paged contract and no longer client-sort the entire server dataset.

### Multi-item UI

- Replaced the one-row form with an Angular `FormArray`.
- Added add/remove product rows.
- Added category-to-product cascade per row.
- Added duplicate-product submission validation.
- Added integer quantity validation and stock validation.
- Added per-row, combined subtotal, PPN, and total calculations.
- API requests now submit `items[]`.
- Existing legacy single-item API fields remain accepted.

### Atomic rollback hardening

- Business-rule failures now explicitly roll back transactions and clear EF change tracking.
- Concurrent save failures return controlled conflict messages instead of leaking partial state.
- SQL deadlock number 1205 is converted to a retry-oriented conflict response.

### Files modified

- `backend/BORahaeHub.API/DTOs/ApiDtos.cs`
- `backend/BORahaeHub.API/Controllers/SalesController.cs`
- `backend/BORahaeHub.API/Services/SaleService.cs`
- `src/app/core/services/api-data.service.ts`
- `src/app/core/models/borahae.models.ts`
- `src/app/pages/sales/sales.ts`
- `src/app/pages/sales/sales.html`
- `src/app/pages/sales/sales.scss`
- `src/app/pages/sales-history/sales-history.ts`
- `tests/BORahaeHub.API.Tests/SaleTransactionIntegrationTests.cs`

## Bundle evaluation

The bundle remains 711.62 kB initial against a 700 kB warning threshold. Route components remain lazy-loaded and no large custom chart or state library was added.

The largest identified dependencies are:

- AdminLTE CSS: 313097 bytes
- Bootstrap Icons CSS: 99556 bytes

The warning was not hidden by changing the budget. Removing these assets safely would require replacing existing layout and icon classes throughout the application.
