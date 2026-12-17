# Engineering Standards — C# / .NET Addendum

**Owner:** Alex
**Scope:** .NET MAUI (LeePrepares), ASP.NET Core (LeePreparesProxy), Azure Functions
**Extends:** `ENGINEERING-STANDARDS.md` — the language-agnostic base document
**Status:** Living document — amend by PR, not by verbal agreement

> This addendum specifies how the base standards are realized in C# and .NET. Where the base document states a principle, this document states the concrete mechanism. If the two ever conflict, the base document governs the intent and this one governs the syntax.

---

## 1. Purpose

This document defines how C# and .NET code is written, reviewed, and maintained across the projects in this portfolio. It exists because these are small-team (often single-developer) systems with long service lifetimes and real operational consequences — a public safety app and the government/nonprofit infrastructure behind it. Code that only the author can maintain is a liability, not an asset.

Two questions govern every review:

1. **Can a competent developer who has never seen this file understand it in one pass?**
2. **When this needs to change in eighteen months, how many places have to change?**

If the answer to the first is no, or the second is more than one, the code is not done.

---

## 2. Guiding Principles

| Principle | What it means in practice |
|---|---|
| **Write once, call everywhere** | A behavior that appears twice becomes a method. Three times means the abstraction was already late. |
| **Explicit over clever** | Readable code that a maintainer can trace beats compact code that requires reconstruction. |
| **Single source of truth** | Configuration, constants, endpoints, cache keys, and magic numbers live in exactly one declared location. |
| **Fail visibly, degrade gracefully** | Errors are logged with context. User-facing failures produce a usable app state, never a blank screen or a crash. |
| **Security is structural, not additive** | Credentials never reach the client. Queries are always parameterized. This is architecture, not a checklist item. |
| **Accessibility is a requirement** | Layouts must survive maximum system font scaling. Untested at large font sizes means untested. |

---

## 3. C# Language Conventions

### 3.1 String Literals — Non-Negotiable

**All displayed and embedded strings use verbatim (`@""`) or raw (`"""`) string literals** unless there is a specific, documented reason otherwise.

```csharp
// Correct
private const string ApiBaseUrl = @"https://proxy.leegov.internal/api/";
await DisplayAlert(@"Connection Error", @"Unable to reach the alert service. Cached data is shown.", @"OK");

const string AlertQuery = """
    SELECT Id, Title, Severity, IssuedUtc
    FROM Alerts
    WHERE Severity >= ? AND IssuedUtc > ?
    ORDER BY IssuedUtc DESC
    """;
```

```csharp
// Incorrect
private const string ApiBaseUrl = "https://proxy.leegov.internal/api/";
const string AlertQuery = "SELECT Id, Title FROM Alerts WHERE Severity >= ? ORDER BY IssuedUtc DESC";
```

Rationale: eliminates escape-sequence bugs in paths, URLs, and SQL; makes multi-line content readable in place; keeps the codebase visually uniform so string content is instantly identifiable.

### 3.2 Naming

- `PascalCase` — types, methods, properties, public constants, events
- `camelCase` — locals and parameters
- `_camelCase` — private instance fields
- `s_camelCase` — private static mutable fields (rare; prefer immutable)
- Async methods end in `Async`. No exceptions.
- Booleans read as assertions: `isCached`, `hasPendingSync`, `canRetry` — never `flag`, `check`, `status`
- Avoid abbreviations that aren't domain-standard. `notification` not `notif`. `FCM`, `AAB`, `APNs` are fine.

### 3.3 Structure

- One public type per file; file name matches the type.
- Member order: constants → static fields → instance fields → constructors → properties → public methods → private methods → nested types.
- `var` only where the right-hand side makes the type obvious (`new`, casts, literals). Otherwise write the type.
- Prefer `readonly` and `const`. Mutability requires justification.
- Guard clauses over nested conditionals. Return early; keep the happy path at the leftmost indentation.

---

## 4. Code Reuse and Consolidation

This is the highest-priority standard in this document. Duplicated logic is the primary source of maintenance cost in these codebases.

### 4.1 The Consolidation Rule

**Second occurrence extracts.** When a block of logic is about to be written a second time — even with minor variation — it becomes a shared method or service before the second copy exists. Parameterize the variation; do not copy and edit.

### 4.2 Where Shared Code Lives

| Kind of logic | Home |
|---|---|
| HTTP calls, retry, deserialization | `Services/ApiService.cs` — one client, one entry point per endpoint |
| Database access | `Services/DatabaseService.cs` — no SQL outside this layer |
| Cross-cutting UI behavior (headers, menus, font scaling) | `MainShell` / shared `ContentView` components |
| Formatting, parsing, unit conversion | `Helpers/` static classes |
| Constants, cache keys, endpoint paths | Dedicated `Constants` class, or `appsettings.json` bound via `IConfiguration` |

### 4.3 Concrete Patterns Already Established

**Single `HttpClient`.** One `static readonly HttpClient` for the application lifetime. Never `new HttpClient()` per call — socket exhaustion and DNS staleness are real failures, not theoretical.

```csharp
private static readonly HttpClient _httpClient = new()
{
    Timeout = TimeSpan.FromSeconds(30)
};
```

**Centralized retry.** All outbound calls route through a single retry helper. Retry policy is defined once and changed in one place.

```csharp
private static async Task<HttpResponseMessage?> GetWithRetryAsync(
    string requestUri,
    int maxAttempts = 3,
    CancellationToken cancellationToken = default)
{
    for (int attempt = 1; attempt <= maxAttempts; attempt++)
    {
        try
        {
            HttpResponseMessage response = await _httpClient.GetAsync(requestUri, cancellationToken);

            if (response.IsSuccessStatusCode || attempt == maxAttempts)
            {
                return response;
            }
        }
        catch (Exception ex) when (attempt < maxAttempts)
        {
            Debug.WriteLine($@"Attempt {attempt} failed for {requestUri}: {ex.Message}");
        }

        await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt)), cancellationToken);
    }

    return null;
}
```

**Shared chrome, built once.** The persistent header, footer, and navigation menu are constructed a single time in `MainShell` with a swappable content region. Per-page reimplementation of shared UI is a review rejection.

**Parallelized independent work.** Independent async operations use `Task.WhenAll` with a projection rather than sequential awaits in a loop.

```csharp
IEnumerable<Task> imageTasks = alerts.Select(async alert => await LoadImageAsync(alert));
await Task.WhenAll(imageTasks);
```

### 4.4 When Not to Abstract

Two blocks that look alike but change for different reasons are not duplication. Do not force them into one method — coupling unrelated concerns produces parameter-flag soup that is worse than the duplication it replaced. Test: *if requirement A changes, must B change too?* If no, keep them separate.

---

## 5. Readability

### 5.1 Method Size and Shape

- A method does one thing at one level of abstraction.
- Roughly 30 lines is the point at which a method should be questioned; 60 is the point at which it is split.
- Maximum nesting depth of three. Deeper means extract a method or invert with guard clauses.
- No boolean parameters that select behavior. `SaveAsync(alert, isDraft: true)` becomes `SaveDraftAsync` and `SavePublishedAsync`.

### 5.2 Comments

Comments explain **why**, never **what**. The code states what it does; if it doesn't, fix the code instead of annotating it.

```csharp
// Correct — non-obvious constraint, saves the next maintainer an hour
// Data-only payload: the top-level "notification" block must be omitted or
// iOS delivers it via the system tray and the handler never fires.

// Incorrect
// Loop through the alerts
```

Platform quirks, workarounds, and hard-won findings **must** be commented with enough context to evaluate later whether the workaround is still needed. These are the comments that pay for themselves.

XML doc comments (`///`) on all public members of shared services. If another file calls it, it gets documented.

### 5.3 Formatting

- Four-space indentation, no tabs.
- Allman braces. Braces always, including single-statement blocks.
- Blank line between logical groups within a method; none between the signature and the first statement.
- Chained LINQ breaks one operator per line when it exceeds one line total.
- Keep lines under roughly 120 characters.

### 5.4 XAML

- Attributes on separate lines once an element exceeds three attributes.
- Style and color values come from `ResourceDictionary`, never inline literals.
- `x:Name` only when code-behind genuinely needs the reference.
- Bindings prefer compiled bindings (`x:DataType`) for performance and compile-time checking.
- Layout values that are computed at runtime (font-scale-dependent heights) are bound, not hardcoded — see §9.

---

## 6. Architecture Standards

### 6.1 Layering

```
UI (XAML + minimal code-behind)
  → ViewModel / page logic
    → Service layer (Api, Database, Notification, Cache)
      → External systems (Azure Function proxy, SQLite, platform APIs)
```

Rules:
- Code-behind handles view lifecycle and view-specific wiring only. Business logic, HTTP, and SQL do not appear there.
- No layer skips a layer. A page does not call `HttpClient` directly.
- Services are injected or resolved through a single registration point (`MauiProgram.cs` / `Program.cs`), never instantiated ad hoc.

### 6.2 Shell and Navigation

`MainShell` owns the persistent frame: header, footer, and the app-wide navigation menu, with a swappable `ContentView` content region. Pages register their content; they do not rebuild the frame.

The long-term target is a **single app-wide menu instance** hosted in `MainShell` wrapping the content host, rather than per-page registration into a static reference. Per-page registration is acceptable as an interim state but is technical debt and should be tracked as such.

### 6.3 Proxy Architecture — Mandatory

Client applications **never hold third-party credentials.** The established pattern is fixed:

```
MAUI app  →  (proxy API key in SecureStorage)
          →  Azure Function
          →  (managed identity)
          →  Key Vault
          →  third-party API (Juvare/WebEOC, SharePoint)
```

The client stores only a proxy key, in `SecureStorage`. Any proposal that places a vendor credential, connection string, or service account in the mobile app is rejected on sight, regardless of obfuscation.

### 6.4 Caching

- Server-side caching uses a singleton `IMemoryCache`.
- Cache keys are named constants sourced from `appsettings.json` via `IConfiguration` — never inline string literals scattered across controllers.
- Every cache entry declares an explicit expiration. No unbounded entries.
- Client-side, SQLite is the offline cache of record; the UI renders from local data and reconciles on refresh so the app remains functional without connectivity.

---

## 7. Data Access

### 7.1 Parameterization — Absolute

All SQLite access uses positional `?` placeholders through `ExecuteAsync` / `QueryAsync`. String concatenation or interpolation into SQL is prohibited without exception.

```csharp
// Correct
await _connection.ExecuteAsync(
    @"UPDATE Alerts SET IsRead = ? WHERE Id = ?",
    isRead,
    alertId);

// Prohibited
await _connection.ExecuteAsync($@"UPDATE Alerts SET IsRead = {isRead} WHERE Id = {alertId}");
```

### 7.2 Model Conventions

- Persistable models carry only serializable primitives. Platform types (`ImageSource`, `Color`, streams) are marked `[Ignore]`.
- Binary content persists as `byte[]` BLOB with a computed, non-persisted property exposing the platform type.
- Models that drive UI implement `INotifyPropertyChanged`; property setters raise change notification and no-op when the value is unchanged.

```csharp
public class Alert : INotifyPropertyChanged
{
    public int Id { get; set; }

    public byte[]? ImageData { get; set; }

    [Ignore]
    public ImageSource? Image =>
        ImageData is { Length: > 0 } data
            ? ImageSource.FromStream(() => new MemoryStream(data))
            : null;
}
```

### 7.3 Migrations

Schema changes are additive where possible. Any destructive migration requires a documented data-preservation path before merge.

---

## 8. Error Handling and Resilience

- Catch specific exception types. Bare `catch (Exception)` is permitted only at an application boundary (top-level handler, retry helper, background task) and must log.
- Never swallow silently. An empty catch block is a review rejection.
- Log with context: what operation, what identifier, what the caller should conclude.
- Every network path has a defined offline behavior. "The screen is blank" is not a defined behavior.
- All async public methods accept a `CancellationToken` and honor it.
- No `async void` outside event handlers.
- No `.Result` or `.Wait()`. Ever.

---

## 9. Accessibility

Accessibility is a functional requirement for a public safety application, not a polish item.

- Hard height constraints require **`HeightRequest`, `MaximumHeightRequest`, and `MinimumHeightRequest` set together.** Setting one alone does not constrain reliably.
- Parent `Grid` rows containing constrained children use **explicit pixel values, not `Auto`** — `Auto` expands under large system font scales and breaks the layout.
- Font-scale-dependent dimensions are computed, not hardcoded, and bound into templates via `x:Reference` where scope requires it.
- Every screen is verified at maximum system font size and under Assistive Access before merge. This is part of the definition of done.

---

## 10. Configuration, Secrets, and Environments

- No secrets in source control. No exceptions, no "temporary" ones.
- Client secrets live in `SecureStorage`. Server secrets live in Key Vault, accessed by managed identity.
- Environment-specific values come from `appsettings.{Environment}.json` or platform configuration — never `#if` branches on connection strings.
- Build configurations use **per-configuration entitlements files** (`Entitlements.Debug.plist`, `Entitlements.plist`) rather than manual toggling. `aps-environment` must be `production` for TestFlight builds.
- `ApplicationVersion` increments on every store upload. Automate this if it is ever forgotten twice.

---

## 11. Async and Performance

- Async all the way down. Do not block on async code.
- Independent operations run concurrently via `Task.WhenAll`; dependent operations stay sequential and are commented as to why.
- Do not `await` inside a loop unless ordering is genuinely required.
- Collection views bind to `ObservableCollection` and update incrementally; do not rebuild and reassign the whole collection on minor change.
- Measure before optimizing. Optimizations without a measurement are speculation and must be justified in the PR.

---

## 12. Documentation

Each project maintains:

- **`README.md`** — what it is, how to build it, how to run it locally, how to deploy it.
- **`DECISIONS.md`** — short dated entries for architectural choices and their rationale, especially platform workarounds. One paragraph each. *Why we chose this and what we rejected.*
- **XML doc comments** on all public service members.

The `DECISIONS.md` file is the highest-leverage document in the repository. Findings like payload structure requirements, build path constraints, or IIS environment variable propagation behavior cost hours to discover and minutes to record.

---

## 13. Review Checklist

Before a change is considered complete:

**Reuse**
- [ ] No logic duplicated from elsewhere in the solution
- [ ] Shared behavior lives in a service or helper, not a page
- [ ] Constants, endpoints, and cache keys declared once

**Readability**
- [ ] All displayed strings use `@""` or `"""`
- [ ] Methods do one thing; nesting ≤ 3
- [ ] Comments explain *why*; platform quirks documented
- [ ] Naming is unambiguous and unabbreviated

**Correctness & Safety**
- [ ] All SQL parameterized with `?` placeholders
- [ ] No credentials in the client; proxy pattern respected
- [ ] Exceptions caught specifically and logged with context
- [ ] Offline/failure state defined and tested

**Maintainability**
- [ ] Layering respected; no HTTP or SQL in code-behind
- [ ] `CancellationToken` plumbed through async paths
- [ ] Configuration externalized, no environment `#if` on values
- [ ] `DECISIONS.md` updated if a non-obvious choice was made

**Accessibility**
- [ ] Verified at maximum font scale
- [ ] Height constraints use all three request properties
- [ ] Parent grid rows use explicit pixel values where required

---

## 14. Amendment

Standards that are not followed are worse than no standards, because they train people to ignore the document. If a rule here is consistently bypassed, either enforce it or remove it. Propose changes by editing this file in a PR with the rationale in the description.
