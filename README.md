# Stash Med

A local-first .NET MAUI app (iOS and Android) for logging medications, medical supplies and other vital items
kept in several places ("stashes"): what is where, when it expires, when it runs low, and when each stash is
due for a check. All user data stays on the device in an encrypted SQLCipher database.

- `docs/PROJECT-BRIEF.md`: the product brief and build order. `PLAN.md`: progress against it.
- `DECISIONS.md`: why things are the way they are.
- `docs/ENGINEERING-STANDARDS*.md`: how code is written here.

## Layout

```
src/StashMed.Core/      net11.0 library, no UI code
  Models/               entities, enums, date windows, intervals
  Data/                 SQLCipher user database, read-only catalog database, repositories
  Services/             alert rules and other logic
src/StashMed/           .NET MAUI app: Shell, views, view models, platform services (SecureStorage, Preferences)
tests/StashMed.Core.Tests/  xUnit v3 tests for Core, run on the desktop against real encrypted database files
```

## Requirements

- .NET 11 SDK (see `global.json`) with the `maui-android` and `maui-ios` workloads.
- Android: the Android SDK and a JDK (21). iOS: a Mac build host with Xcode.

## Build and test

```
dotnet build StashMed.slnx                       # Core and tests
dotnet test --solution StashMed.slnx             # unit tests (Microsoft.Testing.Platform)
dotnet format StashMed.slnx --verify-no-changes  # style check
dotnet build src/StashMed -f net11.0-android     # the app (needs the MAUI workloads)
```

## Run

```
dotnet build src/StashMed -f net11.0-android -t:Run   # on a running emulator or connected device
```
