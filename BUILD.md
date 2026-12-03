# Building AccountingERP

## Prerequisites

| Need | Why |
|---|---|
| Windows 10/11 x64 | the WPF app only runs on Windows |
| [.NET 10 SDK](https://dotnet.microsoft.com/download) (LTS) | `global.json` pins 10.0.x; .NET 8 and 9 reached end of support in November 2026 |
| Git | clone and CI |
| Python 3 (optional) | `scripts/verify-sqlite-guards.py` checks the database guards without .NET |

## Everyday commands

```powershell
dotnet restore AccountingERP.sln
dotnet build   AccountingERP.sln -c Release
dotnet test    AccountingERP.sln -c Release
dotnet run --project src/AccountingERP.Presentation.Wpf -c Release
```

`scripts/build.ps1` runs restore, build and test in one go.

On Linux or macOS the class libraries and both test projects build and run (`dotnet test tests/AccountingERP.UnitTests`),
but the WPF project can only be compiled (`EnableWindowsTargeting` is on), not run. Build the individual projects instead of the solution there.

## Tests

| Project | What it covers | Needs |
|---|---|---|
| `tests/AccountingERP.UnitTests` | Persian text, Jalali dates, rounding/allocation, journal rules, fiscal years, services with in-memory ports, Persian messages | nothing |
| `tests/AccountingERP.IntegrationTests` | real SQLite file: persistence, database guards, rollback after a flush, concurrent posting | write access to the temp folder |

## Release package (self-contained, win-x64)

```powershell
./scripts/publish.ps1
```

creates `artifacts/AccountingERP-Windows-x64.zip` and `artifacts/SHA256SUMS.txt`. The same steps run in `.github/workflows/build.yml`
(restore, guard check, build, test, publish, package, upload). The workflow fails when any test fails.

The package is published **ReadyToRun** (pre-compiled, so the application starts quickly on weak computers) without debug symbols and
with `assets/START-HERE-FA.txt` copied next to the program. If the ReadyToRun step fails in CI, the workflow publishes once more without it
and prints a warning. The target is Windows 11 and Windows 10, 64-bit; Windows 7/8 and 32-bit Windows are not supported.

A single-file EXE is intentionally not produced (SQLite ships a native library; reliability wins over a single file).
The Windows installer is not built yet (see STATUS.md).

## Database migrations

The project has no EF migrations yet; until the first one exists the schema is created from the model and the guards from
`database/sqlite-guards.sql` are installed on start-up. To create the first migration (on a machine with the .NET SDK):

```powershell
./scripts/add-migration.ps1 -Name InitialCreate
```

Once a migration exists, start-up uses `Migrate()` automatically. Databases created before the first migration must be re-created
(there are no production databases at version 0.1.0).

## Versioning

Semantic versioning `MAJOR.MINOR.PATCH`; the version lives in `Directory.Build.props` (`<Version>`) and is shown in the app.
Tag releases as `v0.2.0`.

## Warnings

`TreatWarningsAsErrors` is `false` in `Directory.Build.props` because most of the code has not been compiled by its author.
Turn it on after the first green CI run of the current version and fix whatever the compiler reports.

## Troubleshooting

* `The current .NET SDK does not support targeting .NET 10` — install the .NET 10 SDK.
* Tests fail with a locked database file on Windows — close other tools that opened the temp database; tests clear SQLite connection pools on exit.
* The app does not start — read `%LOCALAPPDATA%\AccountingERP\Logs\app-YYYYMMDD.log`.
