# Stash Med

Local-first .NET MAUI app (iOS, Android) for tracking medications and supplies across several stashes, with an
encrypted SQLCipher database. See `README.md` for layout and commands, `DECISIONS.md` for why,
`docs/PROJECT-BRIEF.md` for the product brief and `PLAN.md` for progress through its build order.

All work in this repo follows the engineering standards below. The .NET addendum's scope line and examples name
other projects (LeePrepares and others); apply its principles and mechanics here.

@docs/ENGINEERING-STANDARDS.md
@docs/ENGINEERING-STANDARDS-DOTNET.md

## Commands

- Build: `dotnet build StashMed.slnx`
- Test: `dotnet test --solution StashMed.slnx`
- Format check: `dotnet format StashMed.slnx --verify-no-changes`
- App (separate, needs MAUI workloads): `dotnet build src/StashMed -f net11.0-android`

## Layout rules

- `StashMed.Core` holds Models, Data and Services and has no UI or MAUI references, so it is tested on the
  desktop. Platform services (SecureStorage, Preferences, notifications, biometrics) live in `src/StashMed`
  behind interfaces declared in Core.
- SQL lives only in `Core/Data`. Every query is parameterized.
- Reference `sqlite-net-sqlcipher` only, never `sqlite-net-pcl`. `StashDatabase` refuses to open if SQLCipher
  is not the loaded SQLite.
- The alert list (`AlertService`/`AlertBuilder`) is the single source for the Alerts tab, its badge and the Home
  stash badges. Hidden and dormant stashes and items never produce alerts.
- Do not build household sharing yet; keep GlobalId, OwnerId, Scope and timestamps on every user-data row.
- Items marked **Open** in the brief are undecided: ask before building them.
