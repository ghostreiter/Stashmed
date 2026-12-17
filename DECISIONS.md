# Decisions

Short dated entries: what we chose, what we rejected, and why.

## 2026-12-17: Clean start on .NET 11 MAUI

The repository held an untouched 2018 Xamarin.Forms template; Xamarin support ended in May 2024. It was removed
and the app started clean on .NET 11 MAUI. The scaffold the brief mentions (Models, Data, README-packages.md)
was not in the repository or elsewhere on disk, so Models and Data were written from the brief. MAUI package
versions follow the installed workload (`VersionOverride="$(MauiVersion)"`), as in AwayDays.

## 2026-12-17: Models, Data and Services in a separate StashMed.Core library

The brief asks for one MAUI project to begin with. A MAUI project only targets device frameworks, so its code
cannot run in a plain desktop test run. Putting Models, Data and Services in a `net11.0` library lets the rules
and the real encrypted database be tested without a device, and is the shared library the brief expects the
admin panel to need later. Platform-dependent pieces (SecureStorage, Preferences) are interfaces in Core,
implemented in the app.

## 2026-12-17: SQLCipher with a raw 256-bit key, and a startup check

`sqlite-net-sqlcipher` with `SQLitePCLRaw.bundle_e_sqlcipher` pinned to its newest 2.1.x. The 32-byte master key
is passed as a `byte[]`, which sqlite-net hands to SQLCipher as a raw key, skipping SQLCipher's passphrase KDF
(the key is already random). If `sqlite-net-pcl` were ever added, plain SQLite could load instead and silently
ignore the key; `StashDatabase` therefore checks `PRAGMA cipher_version` and refuses to open without it. A test
confirms the file on disk has no plain SQLite header and does not contain stored text.

## 2026-12-17: Calendar dates stored as DateTime

sqlite-net 1.9 cannot store `DateOnly`. Expiration and opened dates are `DateTime?` columns holding midnight of
the calendar day, and domain logic reads them as `DateOnly`. Timestamps (`*Utc`) are stored as ticks.

## 2026-12-17: Catalog keyed by package NDC; barcodes compared as GTIN-14

The brief keys `CatalogEntry` on ProductNdc. In the NDC directory one product NDC has several packages (bottle
sizes), each with its own NDC and barcode, so keying on the product would keep one package and lose the other
barcodes. `PackageNdc` is the key; `ProductNdc` is indexed and is still what an Item links to. Scanners report
the same package as UPC-A, EAN-13 or GTIN-14, so barcodes are normalized to 14 digits (`Barcodes.Normalize`) at
both ingest and lookup.

## 2026-12-17: Check reminders: stash checks cover rows that follow the stash

A stock row without its own interval follows its stash's interval (read live, never copied, so changing the
stash default propagates). Such rows do not raise their own check alerts: the stash check covers them, and one
reminder per stash avoids a duplicate alert per bottle. Only rows with their own interval (set directly or
copied from an item default when created) raise a separate check alert. "Mark checked" on a stash stamps the
stash and all of its rows.

## 2026-12-17: Low stock judged per item, stash and unit

Thresholds live on stock rows, but one nearly empty bottle beside a full one is not "low". Rows of the same
item in the same stash and unit are summed, and the highest threshold set on any of them applies.

## 2026-12-17: Android never backs up or transfers app data

`allowBackup="false"` alone does not stop Android 12+ device-to-device transfer, so `dataExtractionRules`
excludes every domain from both cloud backup and device transfer. The equivalent iOS work (Keychain "this
device only", database excluded from device backups) is carried in PLAN.md for the lock-service step.

## 2026-12-17: Local SDK is a .NET 11 release candidate

This machine has SDK 11.0.100-rc.3 and RC MAUI workloads. Android builds print XA0033 because that RC
toolchain cannot parse the JDK 21.0.13 version string; it is harmless. Move `global.json` and the workloads to
the GA release when they are updated.
