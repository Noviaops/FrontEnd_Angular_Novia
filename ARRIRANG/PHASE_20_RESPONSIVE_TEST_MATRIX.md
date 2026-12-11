# PHASE 20 — Responsive Test Matrix

All viewport checks measured `documentElement.scrollWidth` against `documentElement.clientWidth`.

| Viewport | Login | Dashboard | Products | Sales | Sales History | Result |
|---:|---|---|---|---|---|---|
| 320 px | Pass | Pass | Pass | Pass | Pass | No horizontal overflow |
| 375 px | Pass | Pass | Pass | Pass | Pass | No horizontal overflow |
| 390 px | Pass | Pass | Pass | Pass | Pass | No horizontal overflow |
| 768 px | Pass | Pass | Pass | Pass | Pass | No horizontal overflow |
| 1024 px | Pass | Pass | Pass | Pass | Pass | No horizontal overflow |
| 1366 px | Pass | Pass | Pass | Pass | Pass | No horizontal overflow |

Additional 375 px Sales modal validation:

- Multi-item form rendered without overflow.
- Add product worked.
- Category-to-product cascade worked.
- Combined subtotal, PPN, and total displayed correctly.
- Browser submission created and persisted a two-product transaction.

Frontend console observed external image request failures for existing Shopee URLs. These were cross-origin/resource blocking events and did not prevent application layout or transaction operations.
