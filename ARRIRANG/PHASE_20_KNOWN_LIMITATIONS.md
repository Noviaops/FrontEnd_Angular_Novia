# PHASE 20 — Known Limitations

## Bundle size

The Angular production build remains 711.62 kB initial bundle versus the 700 kB warning threshold.

Bundle analysis:

- `admin-lte/dist/css/adminlte.min.css`: 313097 bytes
- `bootstrap-icons/font/bootstrap-icons.css`: 99556 bytes
- Generated CSS: approximately 410 kB

Existing functionality relies on AdminLTE/Bootstrap utility classes and Bootstrap Icons. Removing or replacing these dependencies would require a broad visual migration and was not performed in this phase.

## Testing limitations

- Browser-level automated E2E coverage is not stored as a repeatable Playwright/Vitest suite.
- Live browser viewport checks were executed with Playwright, but not added to the repository test runner.
- Concurrency testing used 2 simultaneous requests in a controlled isolated database.
- No large-scale load test was executed.

## API compatibility

The legacy `GET /api/sales` array response remains available when pagination parameters are omitted. Supplying pagination parameters returns the paged contract.

Invalid sort columns are normalized to `date`. Pagination page values are clamped; per-page values are clamped between 1 and 100.

## Remaining risks

- Multi-item browser editing depends on item snapshots returned by the API.
- A 320 px modal should be verified against a browser keyboard and virtual viewport with a multi-row form; current Playwright overflow checks passed.
- External Shopee product image URLs can be blocked by browser cross-origin policies.
