# Engineering Standards

**Owner:** Alex
**Scope:** All software projects, all languages, all platforms
**Addenda:** Language- and stack-specific supplements extend this document (e.g. `ENGINEERING-STANDARDS-DOTNET.md`)
**Status:** Living document — amend by PR, not by verbal agreement

---

## 1. Purpose

This document defines how code is written, reviewed, and maintained regardless of language, framework, or platform. It is deliberately technology-neutral: the tools change every few years, but the failure modes do not. Duplicated logic still diverges. Undocumented workarounds still cost the same hours twice. Credentials shipped to a client are still compromised.

These are small-team — often single-developer — systems with long service lifetimes and real operational consequences. Code that only its author can maintain is a liability, not an asset.

Two questions govern every review:

1. **Can a competent developer who has never seen this file understand it in one pass?**
2. **When this needs to change in eighteen months, how many places have to change?**

If the answer to the first is no, or the second is more than one, the code is not done.

**How to use this document.** This is the base. Each language or stack in active use gets an addendum that translates these principles into specific syntax, idioms, and tooling. The base states *what and why*; the addendum states *how, in this language*. A new stack is not adopted until its addendum exists — even if that addendum is one page.

---

## 2. Guiding Principles

| Principle | What it means in practice |
|---|---|
| **Write once, call everywhere** | A behavior that appears twice becomes a named unit. Three times means the abstraction was already late. |
| **Explicit over clever** | Readable code a maintainer can trace beats compact code that requires reconstruction. Cleverness is a cost paid by whoever reads it next. |
| **Single source of truth** | Configuration, constants, endpoints, cache keys, and magic values are declared in exactly one location. |
| **Fail visibly, degrade gracefully** | Errors are logged with context. User-facing failures produce a usable state, never a blank screen or a crash. |
| **Security is structural, not additive** | Trust boundaries are architectural decisions. They are not achieved by validation sprinkled at call sites. |
| **Accessibility is a requirement** | Interfaces must survive the extremes users actually configure. Untested at those extremes means untested. |
| **The boring choice usually wins** | Prefer the well-understood approach the team can maintain over the novel one that is marginally better on paper. |

---

## 3. Code Reuse and Consolidation

This is the highest-priority standard in this document. Duplicated logic is the primary source of long-term maintenance cost.

### 3.1 The Consolidation Rule

**Second occurrence extracts.** When a block of logic is about to be written a second time — even with minor variation — it becomes a shared, named unit before the second copy exists. Parameterize the variation; do not copy and edit.

Waiting for a third occurrence is common advice and it is wrong for small teams. By the third copy, the three versions have already drifted, and consolidation becomes an archaeology exercise rather than an extraction.

### 3.2 What Gets Consolidated

Independent of language, these categories belong in shared units rather than repeated at call sites:

- **Outbound communication** — one client, one entry point per operation, one place where timeouts and headers are defined
- **Data access** — query construction and persistence live in a dedicated layer; no storage logic outside it
- **Retry, backoff, and failure policy** — defined once, applied everywhere, changed in one place
- **Shared interface chrome** — navigation, headers, footers, and layout scaffolding are constructed once and composed into, never reimplemented per screen
- **Formatting, parsing, validation, unit conversion** — pure functions in a shared utility module
- **Constants** — endpoints, cache keys, limits, magic numbers, and user-facing message text

### 3.3 Expensive Resources Are Long-Lived

Connection pools, HTTP clients, database handles, compiled patterns, and parser instances are created once and reused for the process lifetime. Creating them per call is a recurring source of resource exhaustion, connection churn, and latency that is invisible in development and severe in production.

Where the platform provides a lifetime or dependency-injection mechanism, use it. Do not manage these by hand at call sites.

### 3.4 When *Not* to Abstract

Two blocks that look alike but change for different reasons are not duplication. Forcing them into one unit produces parameter-flag soup that is worse than the duplication it replaced.

**Test:** *If requirement A changes, must B change too?* If no, keep them separate — and add a one-line comment noting the resemblance is coincidental, so a future reader does not "helpfully" merge them.

Similarly, do not build an abstraction for a variation that does not yet exist. Configurable frameworks written in anticipation of a second use case that never arrives are pure cost.

---

## 4. Readability

### 4.1 Unit Size and Shape

- A function or method does **one thing at one level of abstraction**.
- Roughly 30 lines is the point at which a unit should be questioned; 60 is the point at which it is split.
- **Maximum nesting depth of three.** Deeper means extract a unit, or invert the logic with early returns.
- Guard clauses over nested conditionals. Return early; keep the primary path at the leftmost indentation.
- **No boolean parameters that select behavior.** `save(record, isDraft = true)` becomes two clearly named functions. A caller should not have to read the callee to understand what `true` means.
- Prefer immutability. Mutable state requires justification.

### 4.2 Naming

- Names describe **intent and domain**, not implementation or type.
- Booleans read as assertions: `isCached`, `hasPendingSync`, `canRetry` — never `flag`, `check`, `status`.
- Avoid abbreviations that are not domain-standard. Established acronyms are fine; invented contractions are not.
- Follow the dominant idiom of the language rather than importing conventions from another. Consistency within a codebase beats consistency across your career.
- Asynchronous, blocking, or otherwise surprising operations are named so the surprise is visible at the call site.

### 4.3 Comments

Comments explain **why**, never **what**. The code states what it does; if it does not, fix the code instead of annotating it.

Three categories of comment are mandatory:

1. **Platform quirks and workarounds** — with enough context to later evaluate whether the workaround is still necessary. These are the comments that pay for themselves many times over.
2. **Non-obvious constraints** — ordering requirements, undocumented API behavior, precision or overflow concerns.
3. **Deliberate deviations from these standards** — including the reason.

Public interfaces of shared modules carry documentation comments in whatever form the language and its tooling support. If another file calls it, it gets documented.

### 4.4 Formatting

- **Formatting is automated, not debated.** Every project has a formatter and a linter configured, committed to the repository, and enforced in the build. Style discussions in code review are a signal that the tooling is missing.
- One primary exported type or concept per file; file name matches it.
- Consistent, declared ordering of members within a file — the specific order matters less than that it is the same everywhere.
- Blank lines separate logical groups; they are not decoration.
- Line length is capped at a value the project declares and the formatter enforces.

### 4.5 Literals and Syntax Choices

Where a language offers multiple forms for the same construct, **the project picks one and applies it uniformly.** The specific choice is less important than its consistency and its safety.

Prefer the form that:
- Minimizes escaping (raw or verbatim strings for paths, URLs, patterns, and embedded queries)
- Reads well across multiple lines without concatenation
- Makes the content type immediately identifiable to a reader scanning the file

Embedded content of another language — SQL, HTML, shell, regular expressions — is written in the form that preserves it literally, with its own line breaks and indentation intact. Reconstructing a multi-line query from concatenated fragments is a maintenance tax with no upside.

*See the language addendum for the specific literal form this project mandates.*

---

## 5. Architecture and Layering

### 5.1 Layers

Every application declares its layers and enforces their direction:

```
Presentation  (views, templates, markup)
  → Presentation logic  (view models, controllers, handlers)
    → Domain / service layer  (business rules, orchestration)
      → Infrastructure  (storage, network, platform APIs, external systems)
```

Rules:
- **Presentation code handles lifecycle and view wiring only.** Business rules, network calls, and query construction do not appear there.
- **No layer skips a layer.** A view does not call the network client directly.
- **Dependencies point inward.** Infrastructure knows nothing about presentation.
- **Dependencies are declared at a single composition point,** not instantiated ad hoc throughout the codebase.

### 5.2 Shared Composition Over Repetition

Application-wide structure — navigation, persistent chrome, layout scaffolding — is built once and composed into, with a swappable region for varying content. Per-screen reimplementation of shared structure is a review rejection.

Where an interim pattern exists because the ideal composition is not yet in place, it is **recorded as technical debt with a tracked path to the target state.** Interim solutions that are not written down become permanent by default.

### 5.3 Trust Boundaries

Draw the trust boundary explicitly and enforce it architecturally:

```
Untrusted client  →  (scoped, revocable, client-specific credential)
                  →  Trusted server-side component
                  →  (platform identity, no stored secret)
                  →  Secret store
                  →  Privileged third-party system
```

The client holds only a credential scoped to what that client may do, which can be revoked without touching anything else. **Any proposal that places a privileged credential, connection string, or service account in a client application is rejected on sight, regardless of obfuscation.** Obfuscation is not a security boundary; a client binary is fully readable by anyone who has it.

### 5.4 Caching

- Every cache entry declares an **explicit expiration**. No unbounded entries.
- Cache keys are named constants sourced from configuration — never inline literals scattered across call sites.
- Local persistence is the offline source of record where the application must function without connectivity: render from local data, reconcile on refresh.
- Invalidation strategy is decided and documented when the cache is introduced, not after the first stale-data bug.

---

## 6. Data Access and Persistence

### 6.1 Parameterization — Absolute

**All queries are parameterized.** String concatenation or interpolation of user- or network-supplied values into a query, command, path, or markup is prohibited without exception, in every language and every storage engine.

This extends beyond SQL: shell invocations, file paths, template rendering, and serialized output all follow the same rule — the mechanism differs, the principle does not. Use the platform's escaping or binding facility; never hand-roll it.

### 6.2 Models

- Persisted models carry serializable primitives. Platform-specific, computed, or presentation-only members are excluded from persistence explicitly.
- Binary content persists as bytes with a computed, non-persisted accessor exposing the usable form.
- Models that drive a reactive interface implement the platform's change-notification contract; setters no-op when the value is unchanged.

### 6.3 Schema Evolution

Schema changes are additive where possible. Any destructive migration requires a documented data-preservation path **before merge**, not after the first production run.

---

## 7. Security and Secrets

- **No secrets in source control.** No exceptions, no "temporary" ones. A secret committed and then removed is a secret that has been disclosed and must be rotated.
- Client-side credentials live in the platform's secure storage facility, never in plain configuration, source, or general-purpose local storage.
- Server-side secrets live in a managed secret store, accessed via platform identity rather than a stored bootstrap credential.
- Input from outside the trust boundary is validated at the boundary and treated as hostile within it.
- Dependencies are audited for known vulnerabilities as part of the build, not as an occasional exercise.
- Log messages never contain credentials, tokens, or personally identifying data. Redaction is applied in the logging layer so it cannot be forgotten at call sites.

---

## 8. Error Handling and Resilience

- **Catch specific failures.** Broad catch-all handling is permitted only at an application boundary — top-level handler, retry wrapper, background worker — and must log.
- **Never swallow silently.** An empty error handler is a review rejection. If a failure is genuinely ignorable, a comment states why.
- **Log with context:** what operation, what identifier, what the reader should conclude. A log line that says only that something failed is noise.
- **Every network-dependent path has a defined failure behavior.** "The screen is blank" is not a defined behavior.
- Retry only what is safely retryable. Retries use backoff and a bounded attempt count. Retrying a non-idempotent operation is a correctness bug, not a resilience feature.
- Long-running and cancellable operations accept and honor a cancellation signal throughout the call chain.
- Never block a thread waiting on asynchronous work. Asynchrony is adopted end to end or not at all.

---

## 9. Concurrency and Performance

- Independent operations run concurrently; dependent operations stay sequential **and are commented as to why**, so a future reader does not "optimize" them into a race condition.
- Do not perform a network or I/O round trip inside a loop when the operations are independent and can be issued together.
- Collections bound to a live interface update incrementally rather than being rebuilt and reassigned wholesale on minor change.
- Shared mutable state across concurrent contexts requires an explicit, documented synchronization strategy. "It seems to work" is not one.
- **Measure before optimizing.** An optimization without a measurement is speculation and must be justified in the pull request. An optimization *with* a measurement includes the numbers in the description.

---

## 10. Accessibility and Inclusive Design

Accessibility is a functional requirement, not a polish item. For safety-critical or public-sector work it is also frequently a legal one.

- **Verify at the extremes users actually configure:** largest and smallest text scaling, high contrast, reduced motion, screen reader, keyboard-only navigation, and any platform-specific simplified access mode.
- Layout dimensions that depend on user settings are **computed and bound, never hardcoded**. A layout that only works at default settings does not work.
- Interactive elements carry accessible names and roles. Meaning conveyed by color, position, or shape alone is also conveyed textually.
- Verification at these extremes is **part of the definition of done**, checked before merge rather than after a complaint.

*Platform-specific constraints — which layout properties must be set together, which container behaviors break under scaling — belong in the language addendum.*

---

## 11. Configuration, Environments, and Builds

- Environment-specific values come from external configuration, **never from conditional compilation or branching on build flags**. A connection string selected by an `#if`-equivalent is a deployment incident waiting to happen.
- Configuration has a documented schema and fails fast and loudly on startup when required values are missing. Discovering a missing setting at first use, in production, is avoidable.
- Build and deployment configurations are **declarative and committed**, not manually toggled before release. Anything a human must remember to change before shipping will eventually be forgotten.
- Version identifiers increment automatically. If a manual increment is forgotten twice, automate it.
- The build is reproducible: a clean checkout on a clean machine produces a working artifact using only committed instructions.

---

## 12. Dependencies

- Every dependency is a maintenance commitment. Adding one asks: what is the cost of writing this ourselves, versus the cost of tracking, updating, and eventually replacing it?
- Prefer well-maintained, widely used libraries over novel ones. Check last release date and open issue trends before adopting.
- Dependency versions are pinned or locked, and the lock file is committed.
- Wrap third-party libraries at a boundary you control when they touch a large portion of the codebase. Replacing a library should mean changing one adapter, not two hundred call sites.

---

## 13. Testing and Verification

- Business rules and pure logic have automated tests. Presentation scaffolding generally does not — test what is likely to break and expensive to catch late.
- **Every bug fix adds a test that fails before the fix and passes after.** This is the highest-value test you will ever write, and it is the one most often skipped.
- Tests are readable as specifications: their names state the behavior under test and the expected outcome.
- Tests do not depend on execution order, wall-clock time, network availability, or each other.
- Manual verification steps that cannot reasonably be automated are written down in the pull request so a reviewer can repeat them.

---

## 14. Documentation

Each project maintains three artifacts:

- **`README.md`** — what it is, how to build it, how to run it locally, how to deploy it. Written so that a developer with no context can go from clean checkout to running application without asking a question.
- **`DECISIONS.md`** — short dated entries for architectural choices and their rationale, especially platform workarounds. One paragraph each: *what we chose, what we rejected, and why.*
- **Interface documentation** — on the public surface of shared modules, in the form the language's tooling supports.

`DECISIONS.md` is the highest-leverage document in any repository. Findings that cost hours to discover — undocumented API payload requirements, build toolchain path constraints, service restart semantics for configuration propagation — take minutes to record and save the same hours every time they resurface. Write the entry while the frustration is fresh; you will not write it later.

---

## 15. Review Checklist

Before a change is considered complete:

**Reuse**
- [ ] No logic duplicated from elsewhere in the codebase
- [ ] Shared behavior lives in a shared unit, not in a view or handler
- [ ] Constants, endpoints, and keys declared once
- [ ] Expensive resources reused rather than recreated per call

**Readability**
- [ ] Units do one thing; nesting depth ≤ 3
- [ ] No behavior-selecting boolean parameters
- [ ] Comments explain *why*; platform quirks documented with context
- [ ] Naming is unambiguous and follows project convention
- [ ] Formatter and linter pass clean

**Correctness and Safety**
- [ ] All queries and commands parameterized
- [ ] No privileged credentials on the client side; trust boundary respected
- [ ] Failures caught specifically and logged with context
- [ ] Offline and error states defined and exercised
- [ ] No secrets in source control or logs

**Maintainability**
- [ ] Layering respected; no infrastructure calls in presentation code
- [ ] Cancellation plumbed through long-running paths
- [ ] Configuration externalized, no build-flag branching on values
- [ ] Interim solutions recorded as tracked debt
- [ ] `DECISIONS.md` updated if a non-obvious choice was made

**Verification**
- [ ] Bug fixes include a regression test
- [ ] Verified at accessibility extremes
- [ ] Manual verification steps documented in the pull request

---

## 16. Amendment

Standards that are not followed are worse than no standards, because they train people to ignore the document. If a rule here is consistently bypassed, either enforce it or remove it — leaving it in place while ignoring it corrodes the credibility of every other rule.

Propose changes by editing this file in a pull request with the rationale in the description. Language-specific mechanics belong in the relevant addendum; only principles that hold across every stack belong here.
