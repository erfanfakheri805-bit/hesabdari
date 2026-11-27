# Project status — v0.1.0 (pre-release)

Updated after the first GitHub Actions run (fix 1)

## In short

This repository holds the **foundation** of a Persian accounting application: a double-entry core, a SQLite database that refuses to
corrupt posted data, Persian messages and Jalali dates, 229 automated test cases, a CI workflow and a minimal right-to-left Windows shell.
It is **not a usable accounting product yet**: there are no data-entry screens, no reports other than a trial balance service, no users,
no backup, no installer. Nothing below is claimed to work unless the "How it was verified" table says it was run.

## How it was verified — read this first

The code was written in an environment with **no .NET SDK and no network access**.

| Item | State |
|---|---|
| All C#, XAML and project files compile | **First CI compile done:** Shared, Domain, Application, Infrastructure, UnitTests and IntegrationTests compiled. The WPF project failed with 10 × CS0103 (`Path`, `File`, `Directory` not found): WPF projects do not get `System.IO` as an implicit using. Fixed with `using System.IO;`; the fix itself has not been compiled yet. |
| 229 test cases (140 `[Fact]` + 14 `[Theory]` with 89 data rows) | **Compiled, not yet executed:** the first build stopped before the test step. |
| EF Core mapping (tables, keys, conversions, indexes) | **Compiled, not yet executed.** The integration tests exercise it in CI. |
| Python steps on the GitHub Windows runner | **Passed:** the SQLite guard check (38 checks) and the static checks. |
| SQLite guard triggers (`database/sqlite-guards.sql`) | **Executed** with Python's `sqlite3` (SQLite 3.45.1) against a schema shaped like the EF model: 38 checks pass, including idempotence. |
| Money allocation algorithm | **Executed** as a Python port: the unit-test examples plus 20,000 random cases (exact sum, within one unit of the exact share, deterministic). |
| Jalali dates used in tests | The expected values (Nowruz 1399–1406, leap years, fiscal-year boundaries, 3 Azar 1405 = 2026-11-24) were cross-checked with an independent Python implementation. The C# code itself uses .NET's `PersianCalendar`, which was **not run**. |
| Static checks (`scripts/static-checks.py`) | **Pass**: balanced brackets in 57 files, 665 `Type.Member` references resolve, every error code has one Persian message and all placeholders are supplied, no Arabic letter variants, no `TODO`, no `float`/`double` in production code, XAML handlers/bindings/resources exist, `InlineData` arity matches. The checker was itself tested by planting six typical mistakes (all caught). It is a safety net, **not** a compiler. |

Size: 3,754 lines of production C#, 2,847 lines of tests.

## What to do first

1. Upload the files of the latest fix to the repository and let **Actions → build** run again.
2. If a step is red, send the log of the **first** failing step. The test step has not run yet, so the next likely findings are test failures (a Jalali-date expectation, an EF mapping detail, a database guard).
3. When green: set `TreatWarningsAsErrors` to `true`, create the first migration (`scripts/add-migration.ps1`), bump the Microsoft packages to the latest 10.0.x patch.

## Known restore warnings (warnings, not errors)

NuGet audit reports these during restore; they do not stop the build:

* `SQLitePCLRaw.lib.e_sqlite3 2.1.11` (high, GHSA-2m69-gcr7-jv3q / CVE-2025-6965): the bundled native SQLite is older than 3.50.2, where the upstream fix landed.
  It needs attacker-controlled SQL to be exploited and this application only runs its own fixed queries. Plan: move to a patched SQLite build as soon as one is available for EF Core 10, and check that the app still starts.
* `System.Security.Cryptography.Xml` / `Pkcs` 9.0.0 (several advisories) reach the Infrastructure project only through `Microsoft.EntityFrameworkCore.Design`, which is design-time tooling and is not shipped.
  Plan: move the design-time tooling into a small project outside the solution so the main build no longer restores it.

## Phases of the build order

| # | Phase | State | Notes |
|---|---|---|---|
| 1 | Architecture | Done | layered solution, central packages, CI, docs |
| 2 | Database | Partial | SQLite via the EF model + guards + WAL; **no migrations yet**, no PostgreSQL/SQL Server provider |
| 3 | Accounting core | Done for the journal engine | pending: automatic-accounting mappings, ledger/subsidiary reports, cost-center/project/branch master data |
| 4 | Company + fiscal year | Partial | fiscal year done; company, opening/closing entries and carry-forward not started |
| 5 | Accounts + parties | Partial | chart + detail accounts done; account templates and parties not started |
| 6 | Products + inventory | Not started | |
| 7 | Purchases | Not started | |
| 8 | Sales | Not started | |
| 9 | Treasury | Not started | |
| 10 | Cheques | Not started | |
| 11 | Installments | Not started | the exact allocation helper is ready |
| 12 | Reports | Partial | trial balance and balances only |
| 13 | Security + permissions | Not started | an append-only audit trail exists |
| 14 | Backup + restore | Not started | |
| 15 | Tax | Not started | |
| 16 | Payroll | Not started | |
| 17 | Fixed assets | Not started | |
| 18 | Manufacturing | Not started | |
| 19 | CRM | Not started | |
| 20 | Help + tutorials | Not started | |
| 21 | AI assistant | Not started | |
| 22 | Cloud architecture | Not started | ports separate the use cases from SQLite, which is the groundwork |
| 23 | Installer | Not started | CI produces a self-contained zip with a checksum |
| 24 | GitHub Actions | Done, never run | |
| 25 | Testing | Partial | 229 cases written, never run; no crash/migration/backup tests yet |
| 26 | Final QA | Not started | |
| 27 | Release | Not started | the release quality gate cannot be signed off |

## What exists, by area

* **Journal entries**: balance rule, one side per line, precision, foreign-currency consistency, state machine, approve/post/cancel/reverse, dimensions, detail accounts, optimistic version.
* **Chart of accounts**: group → general → subsidiary, floating detail accounts, nature and normal balance, contra accounts, code/title normalization, (de)activation.
* **Fiscal years**: any first-of-month start, 12 Jalali periods, open/close/reopen/lock, period locks, overlap check.
* **Numbering**: gap-free per fiscal year, consumed inside the posting transaction.
* **Reports**: trial balance with roll-up, balance of an account or detail account, date filters — all from one ledger-totals query.
* **Persian**: error catalog (40 codes), enum labels, Jalali dates, digit and letter normalization, amount parsing and display (rial/toman/any unit).
* **Database**: guards, CHECK constraints, unique indexes, foreign keys, WAL, append-only audit trail.
* **App**: RTL status window, per-monitor DPI manifest, data folder separate from the program, structured JSON-lines log, Persian crash message.

## Known limitations and decisions

* The in-process write gate serializes writers inside one process only; a server needs row-level control.
* No company aggregate yet: `CompanyId` is a plain id.
* No authentication or permissions: the user name is a parameter.
* Dates use .NET's `PersianCalendar`; if it ever disagrees with the official calendar, swap the implementation behind `JalaliDate`.
* `TreatWarningsAsErrors` is off until the first green build.
* The folders `installer/` and `assets/` do not exist yet because there is nothing to put in them (Git does not track empty folders).
* Persian user documentation (`USER-MANUAL-FA.md`) is not written: there is nothing to describe yet. `README.md` is Persian; technical documents are English.
* The NAVID 3 screenshots mentioned in the specification did not arrive (only the text, sent twice). They are needed for the data-entry screens.
* Researched so far: the .NET support lifecycle (.NET 10 LTS is the supported LTS; .NET 8 and 9 ended support in November 2026) and the rial redenomination (display unit kept configurable).
  Not yet researched: e-invoicing, VAT, payroll and insurance rules (their phases have not started; they must be configurable and versioned).

## Suggested next steps

1. Get CI green (compile fixes, if any).
2. Company + accounting templates + chart-of-accounts and journal-entry screens with keyboard shortcuts (needs the screenshots), plus users, roles and the login screen.
3. Backup and restore with verification, then parties, products, warehouses, purchases, sales, treasury, cheques and installments.
