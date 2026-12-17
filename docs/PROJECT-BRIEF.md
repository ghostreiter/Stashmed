# Stash Med: Project Plan and Build Instructions

Audience: Claude Code, doing the initial build of the Stash Med mobile app. Everything below was decided in design sessions with the owner (Alex). Where something is marked **Open**, it was not decided; ask before building it.

> Note added 2026-12-17: the scaffold described below (Models, Data, README-packages.md) was not in the repository. The project was started clean from this brief; see `DECISIONS.md` for where the build departs from it and `PLAN.md` for progress.

A partial scaffold already exists in `StashMed/` (Models, Data, README-packages.md). It has **never been compiled**. Treat it as a starting point to build and fix, not as verified code.

---

## 1. What the app is

Stash Med lets a person log medications, medical supplies and other vital items they keep in several places: the office, a backpack, the car, a medicine cabinet. Each place is called a **stash**. The app shows what is where, when it expires, when it is running low, and reminds the user to check each stash on a schedule.

Principles:

- **Local first.** All user data lives on the device. No server ever holds anyone's inventory.
- **Encryption is critical.** The local database is encrypted at rest. Any cloud backup is an unreadable blob.
- **Catalog, not typing.** Users pick products from a downloaded catalog (seeded from public FDA data), scanning a barcode first.
- **Privacy in the UI too.** Launch lock, optional per-area locks, generic notification text.

### Scope for the first build

- Single user, one device, own items only.
- The data model carries owner IDs and global IDs from day one so household sharing (parent/child, partner/partner) can be added later without a rewrite. **Do not build sharing in the first build.**

---

## 2. Tech stack

- .NET MAUI (iOS and Android), MVVM with CommunityToolkit.Mvvm
- SQLite via `sqlite-net-sqlcipher` (SQLCipher, AES-256). Do not also reference `sqlite-net-pcl`.
- Shell navigation with a bottom tab bar
- SecureStorage (Keychain / Keystore) for the database master key
- Biometric lock via a MAUI biometric plugin (for example `Plugin.Maui.Biometric` or `Plugin.Fingerprint`)
- Local notifications scheduled on the device (no push, no server)
- Admin panel (separate, later phase): ASP.NET Core with a background worker

Project layout (single MAUI project to begin):

```
StashMed/
  Models/       entities and enums, no UI code
  Data/         SQLCipher setup, repositories
  Services/     catalog, backup/encryption, notifications, lock, alert building (no UI code)
  ViewModels/   one per screen
  Views/        one per screen
```

Rule: **Models and Services contain no UI code**, so encryption and alert logic can be unit tested without a device and models can later move into a shared library for the admin panel.

---

## 3. Data model

Two databases:

1. **User database** (`stashmed.db3`, SQLCipher-encrypted): Stash, Item, Stock.
2. **Catalog database** (`catalog.db3`, read-only, unencrypted because it is public data): CatalogEntry. A new release is downloaded to a temp file and swapped in whole, so a failed download never damages the current catalog. It never contains user inventory.

### Base columns (every user-data row)

| Field | Notes |
|---|---|
| Id | local autoincrement |
| GlobalId | GUID, for future sharing |
| OwnerId | GUID of the owning user |
| Scope | `Private` (default) or `Household`; private rows never leave the device |
| CreatedUtc, UpdatedUtc | needed later for sync change records |

### Stash (a place)

- Name, Icon
- Default check interval (count + unit: days, weeks, months), nullable
- LastCheckedUtc
- Status: `Active` or `Hidden` (manual switch)
- Optional yearly date window: start month/day, end month/day. Repeats every year and **must handle windows that wrap New Year** (for example October to March).
- Behavior: a stash is **live** if Active and inside its window (or has no window). **Dormant** means outside its window. **Hidden** means turned off by hand. Neither hidden nor dormant stashes appear on Home or raise alerts. Their contents are kept.

### Item (what the user has, independent of place)

- Name, Category (`Medication`, `Supply`, `Other`)
- Optional catalog link (`CatalogProductNdc`), Barcode, Notes
- **Remembered defaults** that pre-fill the next time this item is added: DefaultUnit, DefaultLowStockThreshold, default check interval, DefaultDaysValidAfterOpening
- Optional **yearly season** (start and end month/day, wrap-safe), for things like allergy medication. Outside it the item is dormant: hidden from lists, no alerts, nothing deleted.
- IsHidden (manual)

### Stock (one item in one stash; one row per bottle/box)

- ItemId, StashId
- Quantity: a plain count
- **Unit** (tablets, mL, boxes). Decision: the unit lives on Stock; Item only holds a default that trickles down into new Stock rows. The same medication can be "tablets" in one stash and "boxes" in another.
- PackageSize (optional, from the catalog, for example 100 per bottle). There is no top-level "container" model.
- Seal state: `Sealed` or `Opened` (quick tap during a stock check)
- ExpirationDate (printed), OpenedDate, DaysValidAfterOpening
- **Effective expiration = the earlier of the printed date and OpenedDate + DaysValidAfterOpening.** When a row is marked opened the app stamps today's date. The after-opening window is usually unknown to the catalog, so the user enters it once and it is remembered as the item default.
- LowStockThreshold (nullable)
- Check interval override (nullable). **Rule: the stash sets the default; a stock row's own interval wins when set.** An empty value falls back to the stash, so changing a stash default updates everything not overridden.
- LastCheckedUtc: the interval counts from here
- Expiration belongs on Stock, because each bottle has its own date.

### CatalogEntry (read-only, downloaded)

ProductNdc (key), PackageNdc, Barcode (UPC/GTIN), Name, GenericName, Strength, DosageForm, Manufacturer, PackageSize, Category, CatalogRelease number.

---

## 4. Screens and navigation

Shell with three bottom tabs: **Stashes**, **Alerts** (badge count), **Settings**. Everything else is a pushed page. **Add Item is a modal flow** (clear cancel, no half-finished back stack). Alert rows deep-link to the right stash or item via Shell routes.

### Stashes (Home)
Stash cards with item count and a warning badge if anything is expiring, low, or overdue. Hidden and dormant stashes are not shown (see Settings).

### Stash detail
Stock list for that stash with quantity, expiration (effective), seal state, and quick plus/minus to adjust counts.

### Add Item (modal)
1. Entry point: from inside a stash the stash is preselected; from Home, ask which stash first.
2. **Barcode scan first.** A search box over the catalog sits beside the scan button (match on name, brand, NDC).
3. **Scan hit:** product details come from the catalog. The user enters only quantity, expiration date and optional low-stock threshold. Remembered defaults (unit, threshold, interval, after-opening days) arrive pre-filled.
4. **Scan miss:** manual entry opens with the scanned barcode attached: name, strength, form. A **simple checkbox** offers to submit the product for review. Only catalog fields (name, strength, form, barcode) are ever submitted. Never quantities, locations, dates or photos of labels with personal info.

### Alerts
One list grouped by urgency, built from a single source of truth (Home badges count this same list):
- **Overdue:** expired items, and stashes/items whose check is past due
- **Due soon:** expiring within the window, and checks coming up this week
- **Low stock:** at or under threshold

Each row says what is wrong, which stash, and offers a one-tap fix: *Mark checked* (resets the interval), a quick quantity update, or replace/remove for expiring items. The expiring-soon window is a **setting, on by default, can be disabled entirely**. Suggested default 30 days with choices of 14, 30, 60. Dormant and hidden stashes/items produce no alerts.

### Settings (each section opens its own small page)
- **Security:** biometric lock on launch, per-area locks (Alerts, Stashes), notification detail toggle
- **Backup:** cloud toggle (off by default), passphrase setup, restore
- **Alerts:** expiring-soon window, on/off
- **Catalog:** current release number, check for updates, downloadable item sets
- **Hidden** and **Dormant**: two **separate** compact views (not one long scrollable list), each grouped by stashes and supplies, with a reveal/reactivate toggle on each row. An optional toggle can show out-of-season things dimmed.

---

## 5. Reminders and notifications

- Local notifications only, scheduled on the device. They work offline and nothing about medications touches a server.
- Reminder types: expiration, low quantity, and recurring stash check-ins ("review the car kit every three months"). Reminders can be per item or per stash; both are in scope.
- iOS limits pending local notifications (about 64), so schedule a **rolling window** (next few weeks) and top it up on app open and whenever stock changes.
- Rebuild the scheduled set whenever stock changes (refill, new expiration, mark opened, season change).
- Optional nudge a few days before a seasonal window opens ("allergy season starts soon, check stock").
- **Notification text is generic by default** ("A stash needs your attention") so lock screens never reveal medication names. A setting turns on detailed text.

---

## 6. Security and encryption

### Launch lock
Biometric prompt covers the whole app on launch by default (privacy). The user can additionally enable stricter per-area locks, especially **Alerts** and individual **stashes**, that prompt again even when the app is already open.

### Local database at rest
- SQLCipher, AES-256, whole file.
- One **master key**: 32 random bytes generated on first launch, stored in SecureStorage (Keychain/Keystore), gated by biometrics. Never derived from the backup passphrase, so the two secrets never overlap.
- Android: set `android:allowBackup="false"` so the OS never uploads the database or key.
- If the device key is lost, the local database cannot be recovered. Recovery is from the passphrase backup.

### Cloud backup (off by default)
- Destination: the user's own iCloud or Google Drive storage. The backup is an unreadable blob there.
- Cipher: AES-256-GCM (`AesGcm` in .NET). Authenticated, so tampering is detected. No custom crypto.
- Key: derived from the user's passphrase with Argon2id (or PBKDF2 with a high iteration count if staying in the standard library) plus a random salt. Derived on demand, never stored.
- Blob format: small versioned header (format version, salt, KDF parameters, nonce) then ciphertext. Versioning lets KDF cost be raised later without breaking old backups.
- Approach: close the connection, copy the encrypted database file, re-encrypt under the passphrase-derived key (SQLCipher rekey on a copy, or encrypt the copy with AES-GCM). Either way the file in the cloud needs the passphrase.
- **Passkeys:** a passkey proves identity but does not give a stable secret to derive a key from unless the WebAuthn PRF extension is used, and platform support is uneven. Practical design: passphrase for backup encryption, biometrics unlocking the locally stored master key.
- Restore on a new phone: user enters the passphrase, the app decrypts the backup and creates a **new** master key for the new device.
- **Lost passphrase = unrecoverable backup**, because the key is never held anywhere. Show a clear warning at setup. Optional printed recovery code (**Open**).
- Recommend an independent security review before public release.

---

## 7. Catalog pipeline and admin panel (later phase, separate project)

- **Seed source:** openFDA National Drug Code (NDC) directory JSON, downloadable as zipped files. It covers listed prescription and OTC drugs, but only those manufacturers list, and **not medical supplies** (bandages, glucose meters). Supplies come from user submissions or another source (**Open**).
- Licensing: government data, free to download. Read the openFDA Terms of Service before shipping. This was not verified in the design sessions, and a legal look is cheap insurance for a public app.
- **Admin panel:** small ASP.NET Core app with a background worker that ingests the openFDA files at regular intervals, **diffs against the catalog**, and shows new, changed and discontinued products.
- **Everything is held for approval.** Nothing publishes to users without the owner's sign-off. Each approved batch becomes a numbered **catalog release**; the app checks for a newer release and downloads it.
- The same panel hosts the **submission moderation queue**: moderation only, no community voting. For now the owner reviews each submission to check the product exists in that strength/quantity. Photos are normally of the bottle or name, so the review must reject any photo containing personally identifiable information and check quality. Prescription bottle labels are the main risk. Preferred approach: no photos for prescription items (name, strength, form and NDC are enough); steer users to retail boxes or manufacturer labels for OTC items; consider on-device redaction later (**Open**).
- Submissions are anonymous and limited to catalog-style fields.

---

## 8. Future: household sharing (design only, do not build yet)

End-to-end encrypted sharing, so a relay server only ever sees ciphertext:

1. **Household key:** random key per household, wrapped (encrypted) to each member's public key. Removing a member means generating a new key and re-wrapping for the remaining members.
2. **Share per item or per stash**, not the whole database. Rows marked Household are encrypted under the household key and published; Private rows never leave the device.
3. **Sync changes, not files:** each edit is a small encrypted change record (timestamp, device ID). Conflicts resolved last-writer-wins per field, which is adequate for stock counts.
4. **Verify people out of band** when linking accounts (short safety code or in-person QR scan) so a malicious server cannot substitute keys.

Preparation already in the model: GlobalId, OwnerId, Scope (default Private), timestamps, and a versioned backup format.

---

## 9. Build order

1. **Get the scaffold compiling.** Create the MAUI project, add packages (see `README-packages.md`), register `IDatabaseKeyProvider`, `StashDatabase`, `CatalogDatabase` in `MauiProgram.cs`, and fix compile errors in the Models and Data folders. Models are unverified.
2. **Unit tests** (no device needed) for: effective expiration, season window including New Year wrap, check-interval fallback (item then stash), `Stock.CreateFrom` default trickle-down, stash live/dormant/hidden logic.
3. **Repositories** in `Data/` for Stash, Item, Stock.
4. **AlertService** in `Services/`: builds the Overdue / Due soon / Low stock list from stocks, stashes and settings, excluding hidden and dormant. Single source of truth for Home badges.
5. **Lock service** (launch biometric, per-area locks) and Settings storage.
6. **Screens and Shell navigation:** Stashes, Stash detail, Alerts, Settings pages (including separate Hidden and Dormant views).
7. **Add Item modal flow:** scan first, catalog search, manual fallback with submit checkbox, remembered defaults.
8. **Catalog download and install:** bundle a small sample catalog for development; implement release check and atomic swap.
9. **Local notifications:** rolling-window scheduling, generic text, rebuild on stock change.
10. **Backup service:** passphrase KDF, AES-GCM blob with versioned header, iCloud/Google Drive upload, restore flow, passphrase-loss warning.
11. **Admin panel** (separate project): openFDA ingest, diff, approval, release publishing, moderation queue.
12. **Pre-release:** security review, openFDA terms check, privacy policy, accessibility pass.

---

## 10. Open questions

- Reminder scope defaults for the first build: per item, per stash, or both (both are planned; confirm UI).
- Optional printed recovery code for the backup passphrase.
- Source for medical supplies that are not in the NDC directory.
- On-device photo redaction versus no photos for prescriptions.
- Exact defaults for the expiring-soon window (suggested 30 days; choices 14/30/60).
- iCloud versus Google Drive first, or both at once.

---

## 11. Already in the scaffold (unbuilt, unverified)

- `Models/`: `EntityBase`, `Enums` (including `CheckInterval`), `SeasonWindow`, `Stash`, `Item`, `Stock`, `CatalogEntry`
- `Data/`: `DatabaseKeyProvider` (SecureStorage master key), `StashDatabase` (SQLCipher connection and table creation), `CatalogDatabase` (read-only catalog, search, barcode lookup, atomic release swap)
- `README-packages.md`: NuGet packages and `MauiProgram.cs` registrations

Known caveat in the scaffold: `Stock.CreateFrom` copies the item's default check interval onto the new row. That is intended only when the item has its own interval (an item-level override). Do not copy the **stash** default onto Stock rows, or changing a stash default will stop propagating.
