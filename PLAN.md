# Plan

Progress through the build order in `docs/PROJECT-BRIEF.md` §9.

| # | Step | Status |
|---|---|---|
| 1 | Project compiling: MAUI app, packages, Models, Data, registrations | Done 2026-12-17 |
| 2 | Unit tests: effective expiration, season wrap, interval fallback, `Stock.CreateFrom`, stash visibility | Done 2026-12-17 |
| 3 | Repositories for Stash, Item, Stock | Done 2026-12-17 |
| 4 | AlertService (Overdue / Due soon / Low stock, single source for badges) | Done 2026-12-17 |
| 5 | Lock service (launch biometric, per-area locks) and Settings storage | Not started (alert settings store exists) |
| 6 | Screens and Shell navigation | Tab bar with placeholder pages only |
| 7 | Add Item modal flow | Not started |
| 8 | Catalog download and install | Install/swap, search and barcode lookup done; download and sample catalog not started |
| 9 | Local notifications | Not started |
| 10 | Backup service | Not started |
| 11 | Admin panel (separate project) | Not started |
| 12 | Pre-release checks | Not started |

## Carried into later steps

- Step 5: gate the master key behind biometrics; on iOS store it Keychain "this device only" and exclude the
  database file from device backups (the Android side is done in the manifest).
- Step 8: confirm the native SQLCipher library in the APK meets Android's 16 KB page-size requirement.
