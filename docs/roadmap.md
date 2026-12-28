# PerFi roadmap

> **History.** Much of this is now built. What is left is in [roadmap-v2.md](./roadmap-v2.md).

The UI is redesigned once (Phase 1). Later features then fill slots that already exist. **Phase 1 is built.**

Each section below is written so an implementation plan can be made from it on its own. It is a specification, not a plan.

- **Design:** [mockups/v4](./mockups/v4/index.html). The **Phase 1 / All features** switch shows what ships first and what is added later.
- **Mockup math is illustrative.** The JavaScript stands in for a backend. Do not port it; where this document and the mockup disagree, this document wins.
- **Data models below are suggestions.** Finalise each one together with its migration.

## Contents

1. [Overview](#overview)
2. [Rules for every phase](#rules-for-every-phase)
3. [Current code](#current-code)
4. [Phase 1: the new UI](#phase-1-the-new-ui) (done)
5. [Later features](#later-features)
6. [Retirement](#retirement)
7. [Tax and benefit rules to confirm](#tax-and-benefit-rules-to-confirm)

## Overview

| ID | Feature | DB change | Needs first |
|---|---|---|---|
| ~~P1~~ | [New UI](#phase-1-the-new-ui) (done) | No | — |
| L1 | [Tax treatment per account](#l1-tax-treatment-per-account) | Yes | P1 |
| L2 | [Account type kind](#l2-account-type-kind) | Yes | P1 |
| L3 | [Close an account](#l3-close-an-account) | Yes | P1 |
| L5 | [Estimated cost basis](#l5-estimated-cost-basis) | No | L1 |
| L6 | [Paycheck: gross, taxes, net](#l6-paycheck-gross-taxes-net) | Yes | L1 |
| L7 | [Goals](#l7-goals) | Yes | P1 |
| L9 | [Plaid connections](#l9-plaid-connections) (deferred) | Yes | L2 |
| L10 | [Credit card statements](#l10-credit-card-statements) (deferred) | Yes | L9 |
| L11 | [Market prices and watchlist](#l11-market-prices-and-watchlist) | Yes | P1 |
| L12 | [Allocation plan (stocks to bonds)](#l12-allocation-plan-stocks-to-bonds) | Yes | P1 |
| L13 | [CSV import](#l13-csv-import) (deferred) | Maybe | — |
| R0 | [Retirement assumptions](#r0-retirement-assumptions) | Yes | P1 |
| R1 | [Retirement budget](#r1-retirement-budget) | Yes | R0 |
| R2 | [What if](#r2-what-if) | Optional | R0 |
| R3 | [Stop investing](#r3-stop-investing) | No | R2 |
| R4 | [Retire age](#r4-retire-age) | No | L1, L5, R2 |
| R5 | [Withdrawals](#r5-withdrawals) | No | L1, L5, R2 |
| R6 | [Monte Carlo](#r6-monte-carlo) | Optional | R5 |

Suggested order: L2, L1, L3, L11, R0, R1, R2, R3, L5, L12, R4, R5, R6, L6, L7. Change it to suit what you want to see first. **Deferred**, to be handled separately and probably last: L9, L10, L13.

Dropped (the other IDs keep their numbers):
- L4, recording the Roth conversion: nothing needs recording. See [Definitions](#definitions).
- L8, loan terms and the mortgage payoff date: not worth it.

---

## Rules for every phase

### How the app is used

Every two weeks, on an iPad in landscape with a keyboard: update balances, then enter contributions. Balances nearly always change. Contributions are almost always the same as last time. You are the only user.

### Priorities

1. Am I better off, and why (you, employer, market).
2. Am I saving enough.
3. Where the money goes.
4. When I can retire.

### UI

- Short titles and labels. No questions, sentences or explanations.
- iPad landscape behaves like a small desktop. Phone is for checking.
- Anything not built yet is marked **Planned**, in its final place.
- Green and red mean change, not a positive or negative balance.
- Every chart shows all values at the point you hover or tap.
- Clicking or tabbing into a box selects all of it, so typing replaces the value.

### HYSA

The HYSA is emergency savings that is meant to sit untouched. It is background information.

- Never in the savings rate, invested totals or retirement money.
- Never merged with Cash.
- No prominent space: last row in the Net Worth card, not in the Home update card, collapsed by default in History, Separate charts, Update contributions and Plan, a footnote on Contributions.
- Not in milestones, Upcoming or goals samples.

### Contributors

| Contributor | Counts as |
|---|---|
| Self | You |
| Employer | Employer |
| Other | Neither |

"Other" stays out of You, Employer, both savings rates and invested totals. It counts toward balances and the projection, and is subtracted when working out Market so it does not look like growth. Show an **Other** line only when there is some.

### Account kinds

Grouping uses the **account type** you assigned, never the account name.

| Account type | Kind | Group |
|---|---|---|
| 401k | 401k | Retirement |
| IRA | IRA | Retirement |
| HSA | HSA | Health |
| Brokerage | Brokerage | Investing |
| Asset | Property | Property |
| Mortgage | Mortgage | Debt |
| Student Loan, Car Loan | Loan | Debt |
| Credit Card | Credit card | Debt |
| Checking | Cash | Cash |
| Savings | HYSA | HYSA |
| anything else | Other | Other |

- **Invested** = 401k, IRA, HSA and Brokerage.
- Group order: Retirement, Health, Investing, Property, Debt, Cash, HYSA, Other. "Other" shows only when used.
- Type says nothing about tax. Traditional and Roth 401k are separate accounts of the same type; until L1 they add up as 401k and are listed by your account names.
- Your Account type groups are not used for grouping on the new screens. They stay in Settings.

### Definitions

| Term | Meaning |
|---|---|
| Entry | One balance update (`FinanceSnapshot`) |
| Value on a date | The last entry on or before it. No interpolation |
| Year start | The last entry of the previous year, or the first entry ever |
| Change over N | Latest entry against the Nth entry before it. **YTD** uses year start. **All** uses the first entry |
| You, Employer, Other | Contributions dated after the earlier entry and on or before the later one |
| Market | Change in invested balances − You − Employer − Other |
| Savings rate, yours | Your invested contributions ÷ gross pay |
| Savings rate, with employer | Yours plus employer ÷ gross pay |
| Gross pay | Salary in effect on each payday ÷ pay periods per year. The yearly bonus is left out until L6 records it |
| Full year | Recorded contributions + plan amounts for paydays after the last entry |
| Pace | Average change per entry over the last 26 entries. Used for all estimates |
| Spending "usual" | Average of the previous 3 months |

Market also includes interest, dividends, fees and anything not recorded, such as HSA withdrawals or rollovers in from outside. A contribution dated before the money posts shows as a dip, then a gain.

**Backdoor Roth conversion: record nothing.** Market is worked out with both IRAs combined, so the drop in the Traditional IRA and the rise in the Roth IRA cancel out. Do not enter it as a contribution. An entry taken while the money is between the two shows a dip, then a matching gain. Account lines still show the move, because the balances really did change.

### Engineering

- **All money math lives in `PerFi.Application` and `PerFi.Domain`** and is returned by the API ready to draw. Blazor formats numbers and handles view state (what is shown, open or hovered).
- What-if and simulations: the UI sends inputs, the API returns results.
- The BFF forwards any path to the API (`/{**path}`), so new endpoints need no BFF change. It cancels calls after **15 seconds**.
- Every new stored entity is scoped by `UserId`.
- Every database change also updates the console backup (`PerFi.Console/Backup`): export, import, `CurrentSchemaVersion`. Import currently rejects any other version, so keep older backups importable.
- Export a backup before applying a migration to real data.
- Add focused tests for new calculations and endpoints in the existing test projects.
- Never put real financial data, tokens or keys in code, tests, logs or documentation.

---

## Current code

| Area | What exists |
|---|---|
| Entities | Account, AccountType, AccountTypeGroup, Institution, FinanceSnapshot, AccountBalance, Contribution, AccountContributionPlan, SalaryProgression, UserConfiguration, Transaction, TransactionCategory, TransactionCategoryGroup |
| Account | name, type, institution, order, `ExpectedAnnualGrowthPercentage`. No closed flag |
| Contribution | date, amount (not zero), contributor, account. No duplicate check |
| Contribution plan | account, contributor, effective date, per-paycheck and annual amounts in $ or %, each with a yearly increase |
| User configuration | birth date, pay cycle, reference pay date, salary raise %, inflation %, retirement age |
| Snapshots API | list, get, create, update, delete, `bulk-update-cells`. Create accepts any subset of accounts, at least one. Dates are not unique |
| Other APIs | Full CRUD for accounts, types, type groups, institutions, contributions, plans, salaries, transactions, categories, category groups; reorder where it applies |
| Screen APIs | `api/home`, `api/update/form`, `api/networth/*`, `api/savings/*`, `api/spending/summary`, `api/progress/*`, `api/retirement/overview`, `api/accounttypes/kinds` |
| Read models | `PerFi.Domain/Entities/Insights` |
| Calculations | `PerFi.Application/Services/Insights`: `Ledger`, `AccountKindMap` (the Account kinds table), `PaySchedule`, `ContributionLimits`, `Milestones`, one calculator per screen |
| Projection services | `NetWorthProjectionCalculator`, `ContributionPlanCalculator`, `PayDateSequenceGenerator`, `SalaryLookup`, `InflationAdjuster`. `GET api/networthprojection` still exists; no screen calls it |
| UI | `PerFi.Blazor/Pages` (one folder per section), shared pieces in `Components`, SVG charts in `Components/Charts` |
| Example data | `PerFi.Console/ExampleData/ui_example_backup.json` (made up) |

Behaviour to know:

- Income is a positive transaction, spending a negative one.
- The projection groups by account type name. A debt with 0% growth and no plan is never paid down.
- Kind comes from the account type **name**, until L2 stores it.
- 2027 limits: only the HSA is entered. Add 401k and IRA to `ContributionLimits` when the IRS publishes them.

Known issues, older than Phase 1 and not fixed by it:

| Issue | Effect | Where |
|---|---|---|
| `bulk-update-cells` opens its own transaction while connection retries are on | Always fails on SQL Server. History saves each changed entry with `PUT` instead | `FinanceSnapshotRepository` |
| The BFF writes a body on `204` responses | Saves work, but the connection is cut and the BFF logs an error | `PerFi.Blazor.BFF` |
| Creating an account type or institution puts the whole object into the `Location` header | None in the UI, which ignores it | `AccountTypesController`, `InstitutionsController` |
| The database health check does not trust the local certificate | Container shows unhealthy but works | `docker-compose.yml` |

---

## Phase 1: the new UI

**Built.** This is how the screens behave now. It made no database changes. Every **Planned** slot is in place and empty (shown as "—").

### Navigation

Home, Net Worth, Savings, Spending, Retirement, Progress on the left; Update and Settings on the right.

| Current | New |
|---|---|
| Net Worth: Data Grid | Update (entry), Net Worth → History (viewing, editing) |
| Net Worth: Trends | Net Worth → Summary |
| Net Worth: Milestones | Progress → Milestones |
| Cash Flow: Overview, Categories | Spending → Summary |
| Cash Flow: Transactions | Spending → Transactions |
| Cash Flow: Contributions | Savings → Contributions, Update |
| Projection: Trends, Detail | Retirement → Overview, Progress → Years |
| Settings: contribution plans | Savings → Plan |

Every screen has a clear empty state (never show missing data as zero).

### Change over control

1, 6, 13, 26, YTD, All, or any typed number of entries. It sits in the header of Net Worth (Summary, Investments, History) and, as a compact list, **inside the Home Net Worth card**, because it affects only that card. The two share one setting.

### Home

| Card | Content |
|---|---|
| Update | Last update date, next due date (next payday), invested contributions ready to copy (no HYSA), Update button |
| Net Worth | Total, change over the range, and rows: You, Employer, Market, Cash/debt/property, HYSA |
| Invested · year | So far, full year, savings rate yours and with employer |
| Spending · month | Total, difference from 3-month average, the three categories that differ most |
| Retirement | Planned |

No checking or card balances on Home.

### Update

- Date defaults to the next payday.
- Balances grouped by institution. Each row: previous value, **blank** new box, change.
- Enter moves to the next box. Enter on a blank box keeps the previous value. ⌘↵ saves.
- Save stays off until every balance has a value.
- Debts are typed as positive "owed" amounts and stored negative.
- A large, unusual change highlights the box (mockup: over $5,000 and over 15%).
- Contributions: **Copy last** (default) or **From plan**. Each row can be unticked or edited. A row that differs from the plan shows the plan amount. HYSA rows are collapsed.
- A bar shows net worth, change, you, employer and market while typing. These previews are the one place the browser adds numbers up.
- Paycheck: Planned (L6).
- Saving uses the existing snapshot and contribution endpoints.
- The API does not block duplicates: warn if an entry already exists for the date, and never offer a copy for a date that already has contributions.
- Saving is several requests. If one fails, say what was saved and allow a safe retry. An all-or-nothing save needs `Infrastructure` work; decide later.

### Net Worth

**Summary**
- Total and change. **Combined** (stacked chart, a toggle per group) or **Separate** (one chart per group with its accounts; HYSA collapsed).
- Change card: You, Employer, Market, Debt, Property, Cash, HYSA, Total.
- Latest milestones, linking to Progress.
- Charts always show at least 14 entries, even when the range is shorter.

**Investments**
- You, Employer and Market as separate values: totals, a chart per entry, and a table per account type (balance, each of the three, change).
- Markets strip: Planned (L11).

**History**
- Newest entries as columns. Groups collapse; HYSA starts collapsed. Net worth row.
- Each row: trend line, change and % over the range.
- Switch cells between values and change per entry.
- **Edit** changes cells and an entry's date, and deletes entries. Every entry is reachable. Each changed entry is saved with its own `PUT`.

**Markets** — Planned (L11).

### Savings

**Contributions** (year picked with ‹ year ▾ ›, so any number of years stays compact)
- Tiles: invested so far and full year; savings rate yours; with employer.
- Pace chart: running total this year, last year, and projected.
- Limits per type (401k, IRA, HSA): used against limit, and "under at this pace". Employer money counts for HSA, not for the 401k employee limit. IRA is one combined limit.
- By month and by year charts.
- Collapsed **Numbers** (so far, full year, % of gross; by account type) and **Entries** (add, edit, delete).
- HYSA balance and amount added as a footnote.
- Limits are constants in `PerFi.Application`, keyed by year. Show no limit for a year without one. Your HSA coverage is **self-only** ($4,400 for 2026, employer money included).

**Plan**
- Yearly totals (you, employer, total) and one row per account: now, per paycheck, per year, next change. HYSA collapsed.
- **Change** records what you have set in Fidelity or payroll, with an effective date. A future date is an upcoming change and is used by the projection.
- Preview: per paycheck, per year, and limit use, calculated by the API with `ContributionPlanCalculator` so it matches the projection.

| Editor | Existing field |
|---|---|
| $ every paycheck | `DollarAmountPerPayCycle` |
| % of salary every paycheck | `PercentagePerPayCycle` |
| $ once a year | `DollarAmountAnnual` |
| % of salary once a year | `PercentageAnnual` |
| Yearly increase, $ or % | the matching `...AnnualIncrease` field |
| Effective | `EffectiveDate` (a change adds a row, so history is kept) |
| Stop contributing | a row with all zeros |

- "Once a year" is paid as one lump on the first paycheck of the year. Increases apply each calendar year after the start year.
- A row can combine several amounts, and increases can be in dollars. The mockup shows neither; keep an "advanced" view so existing rows can be edited without losing data.

**Paycheck** — Planned (L6).

### Spending

**Summary** (month picked with ‹ month ▾ ›, across all years with data)
- Stats: 3-month average → selected month → difference.
- Table by category **group**, then category: 3-month average, month, a bar against usual, difference. Groups collapse. Hover shows recent months.
- Every bar puts "usual" at the same position, so anything past the line is above average.
- Differences within $5 are neutral.
- Spending counts on the transaction date. Credit card payments must not be entered as spending.
- No income or "Left" figure.

**Transactions**
- List with add, edit, delete and category. Bank connections: Planned (L9).

**Cards** — Planned (L10).

### Retirement

**Overview**
- Invested at retirement age, 4% of it, salary then, income as % of salary.
- Chart by age: actual history, then the projection, with a retirement marker. Today's dollars.
- Year by year: age, added, growth, balance.
- Uses the existing projection, which ends at the retirement age. Invested = 401k, IRA, HSA and Brokerage only.
- Projection fix: a debt with 0% growth and no plan is never paid down; do not drop it or its type from results.

**What if, Stop investing** and the other retirement tabs — Planned (R1–R6).

### Progress

All of this is Phase 1.

**Milestones**
- Pick: net worth, invested, retirement, health, investing.
- Levels reached with date, age and time taken, plus an estimate for the next. Steps: net worth $50k, invested $25k, retirement $25k, health $5k, investing $5k.
- Value on each birthday and each January 1, with the change from the one before.
- Records: best entry, best and worst market entry, lifetime you and market.
- Goals: Planned (L7).

**Upcoming** (next 12 months, then later)
- Plan changes, next milestone levels, loan payoff estimates.
- Ages: rule-of-55 year, 59½, Social Security 62, Medicare 65, required distributions 75.

**Years**
- Chart: you, employer and market by year.
- Table: start, end, change, you, employer, market, debt paid, savings rates, spending (only where transactions exist), best and worst entry. A partial first or current year is labelled.

**Debt**
- Total owed, paid since tracking, property − mortgage (all Asset balances less mortgage balances).
- Per loan: owed, paid, chart. Credit cards are excluded.
- Payoff estimate at recent pace for loans only. **None for the mortgage.**

### Settings

Profile, Salary, Accounts, Account types, Categories. Keep everything the current Settings can do: add, edit, delete, reorder, and each account's expected growth %. Taxes and Social Security: Planned (R0).

### Backend the screens need

Read models (names are suggestions). Existing CRUD endpoints stay.

| Screen | Returns |
|---|---|
| Home | Update status, net worth change breakdown, year invested and rates, month spending and top movers |
| Net worth summary | For a range: per-group series and changes, accounts |
| Investments | For a range: you, employer, market, other — total, per entry, per type |
| History | Entries with per-account and per-group values, range change and % |
| Contributions year | Totals, rates, pace series, limits, by month, by year |
| Plan overview and preview | Current and next row per account and contributor, amounts, limit use |
| Spending month | Groups and categories with month, 3-month average, recent months |
| Update form | Accounts with previous balances; draft contributions from last entry or plan |
| Milestones, Upcoming, Years, Debt | As described above |

Preparing later features ahead of their migration is allowed in Domain, Application, API and UI with mock data, never in `Infrastructure` or the database. Phase 1 added only empty Planned slots, so design each feature's read models and stored entities with the feature.

### Removed

The "Today's dollars / Nominal" switch, the projection accuracy table, the income vs expenses chart, the global date range bar (replaced by per-screen controls), and adding one contribution on several dates at once.

---

## Later features

One at a time, each with its own migration.

### L1. Tax treatment per account
- **Goal:** tell pre-tax from Roth money without relying on names.
- **Screens:** Settings → Accounts → **Tax**. Later used by Paycheck and retirement.

| Tax | Going in | Coming out | Examples |
|---|---|---|---|
| Pre-tax (tax-deferred) | Not taxed | Taxed as income | Traditional 401k, Traditional IRA |
| Roth | Already taxed | Tax-free if qualified | Roth 401k, Roth IRA |
| HSA | Not taxed | Tax-free for medical costs | HSA |
| Taxable | Already taxed | Gains and interest taxed | Brokerage, HYSA |
| None | — | — | Property, debt, cash |

- "Post-tax" is not a choice, because it could mean Roth or Taxable.
- Set your Traditional IRA to **Roth**: it only holds money on its way to the Roth IRA. Choose Pre-tax if you ever keep pre-tax money there.
- **Data:** `TaxTreatment` on Account, default None.
- **Code:** account command, validation, DTOs, Settings, backup.
- **Done when:** each invested account has a value you chose, and nothing guesses it from the name.
- **Note:** moving payroll 401k contributions from Traditional to Roth is just plan rows on two accounts (Plan screen). Employer match is usually pre-tax; it can go to the pre-tax account.

### L2. Account type kind
- **Goal:** replace the fixed name mapping, so renaming or adding a type cannot break grouping.
- **Screens:** Settings → Account types → **Kind**.
- **Data:** `Kind` on AccountType: 401k, IRA, HSA, Brokerage, HYSA, Cash, Property, Mortgage, Loan, Credit card, Other. The migration fills it using the Phase 1 mapping.
- **Code:** account type command and DTOs, kind lookup in Application, backup.
- **Done when:** no calculation looks at a type name.

### L3. Close an account
- **Goal:** stop typing zeros for paid-off loans and closed accounts.
- **Data:** `ClosedDate` on Account.
- **Behaviour:** hidden from Update, Plan and Settings lists by default; history and totals before the date are unchanged.

### L5. Estimated cost basis
- **Goal:** know roughly how much money can be reached without tax or penalty.
- **Your notes:** roughly correct is enough; use whatever data is available.
- **No typing and no database change.** Calculated from your entries and contributions:

| Money | Estimate |
|---|---|
| Roth, reachable | Assumed share of the Roth balances at your first entry + your own contributions since to Roth accounts (both IRAs and Roth 401k) |
| Taxable cost basis | Assumed share of the Brokerage balance at your first entry + your contributions since |

- The assumed share defaults to 60% and is editable (R0). Never estimate more than the current balance.
- **Rules:** converted backdoor money counts like a contribution, because the 5-year penalty applies only to the part that was taxed at conversion. No conversion dates are needed. Roth 401k contributions assume you roll that account into the Roth IRA when you leave.
- **Screens:** used by R4–R6, labelled as an estimate.

### L6. Paycheck: gross, taxes, net
- **Your notes:** track gross income, taxes and net income, every paycheck. Maybe read the payslip PDF later. HSA goes through payroll. The bonus is like one extra paycheck a year.
- **Screens:**
  - Update → Paycheck: copied from the last regular paycheck, edit what changed. **Add bonus** for the yearly one.
  - Savings → Paycheck: gross split into pre-tax, taxes, Roth, take-home, and what is invested from take-home; yearly gross, taxes, take-home and tax rate.
  - Savings rate goal on Contributions.
- **Data:** one record per paycheck: pay date, type (regular or bonus), gross, lines (401k pre-tax, 401k Roth, HSA, federal, state, Social Security, Medicare, other), take-home. Savings rate goal on UserConfiguration.
- **Rules:**
  - Recorded gross, bonus included, replaces salary-based gross in savings rates.
  - HSA through payroll is taken before income tax, Social Security and Medicare.
  - A bonus is never copied forward.
  - Payroll amounts should agree with plan rows; show differences.
- **Second step, payslip PDF:** **Import payslip** fills the boxes for you to check. Read the PDF's text first; use OCR only if it is an image. Process it on your own server, send it to no outside service, and keep no copy. Planning this needs a sample with personal details removed, kept out of the repository.

### L7. Goals
- **Screens:** Progress → Milestones → Goals, and Upcoming.
- **Data:** `Goal`: name, measure (net worth, invested, or a group), target amount, optional date.
- **Behaviour:** progress bar, estimated date at pace, on track or behind when a date is set.

### L9. Plaid connections
- **Status:** deferred, probably last. Nothing to decide now.
- **Your notes:** connect to as many institutions as possible, so entries and transactions arrive automatically. Manual entry stays.
- **Screens:** Update rows show **Synced** (read only) or **Connect**. Spending → Transactions → Bank connections. Settings → Accounts → Source.
- **Data:** connection (institution, item id, **encrypted** access token, status, last sync, sync cursor); link from Account to external account; external id and pending flag on Transaction; payee → category rules; transfer marker.
- **Code:** a provider interface in Application with manual and Plaid implementations in `Infrastructure`; Plaid Link needs JavaScript interop in Blazor.
- **Plaid products:** Balance, Transactions (`/transactions/sync`), Investments (holdings and transactions; could record contributions automatically), Liabilities (card statements). US and Canada for Liabilities.
- **Rules:**
  - A card payment from checking is a **transfer**, not spending, or everything counts twice.
  - Imported transactions must not duplicate manual ones.
  - Synced balances fill a draft that you confirm on Update.
  - Tokens are never logged, never sent to the browser, never in backups.
- **When it is picked up:** check your institutions are supported and the pricing; where PerFi is hosted (webhooks need a public address; on-demand refresh does not); how to store the encryption key.

### L10. Credit card statements
- **Status:** deferred with L9.
- **Your notes:** most spending goes on cards and is paid in full from checking the next month.
- **Screens:** Spending → Cards: statement balance, due date, paid from, checking after payment, current balance including new charges, charged this month.
- **Data:** card statement: account, statement date, due date, statement balance, minimum payment (from L9).
- **Rules:** spending still counts on the transaction date. This screen is about cash timing only.

### L11. Market prices and watchlist
- **Your notes:** pull S&P 500 and FXAIX changes daily, track other symbols, and see how much movement is the market rather than contributions.
- **Screens:** Net Worth → Markets: table (symbol, name, price, day, range, trend, remove), add a symbol, price chart (1M, 6M, YTD, 1Y, 5Y), **vs my investments**. Investments tab strip: watched symbols and "your estimate today".
- **Data:** watched symbol (per user: symbol, name, order); daily price (shared: symbol, date, close, adjusted close).
- **Code:** provider interface in Application, HTTP client in `Infrastructure`, daily fetch plus backfill when a symbol is added. Key in local configuration.
- **Rules:**
  - "vs my investments" compares percent change with contributions removed (time-weighted), starting at your first entry.
  - Use adjusted close so dividends are counted.
  - "Estimate today" = invested × FXAIX day change. It assumes everything follows FXAIX and must be labelled an estimate.
  - A mutual fund has one price a day.
- **Yours to research before planning:** the price provider and data details. Index data such as the S&P 500 may need a licence; a fund or ETF that tracks it avoids that.

### L12. Allocation plan (stocks to bonds)
- **Your notes:** move from S&P 500 to bonds over time, with different expected returns, and use it in retirement planning.
- **Screens:** Retirement → Allocation: stock % from each age; expected return and volatility for stocks and bonds. What if and Monte Carlo can switch it on.
- **Data:** allocation steps (age, stock %); asset assumptions.
- **Rules:** when on, it replaces the before/after returns and each account's expected growth % for invested accounts.
- **Later:** actual allocation per account (manual or from Plaid holdings) and a "time to rebalance" flag.

### L13. CSV import
- **Status:** deferred, handled separately. Nothing to decide now.
- **Your notes:** a later fallback for institutions Plaid cannot reach.
- **Behaviour:** upload, map columns (remembered per institution), preview, skip duplicates, assign categories. Transactions first, then balances.

---

## Retirement

**Your notes:**
- Retire around 55 with about the same income as your salary at that time, to spend on travel and experiences.
- 4% withdrawal rate. Manage tax brackets and penalties, pulling from different accounts.
- Decide whether to wait for the rule of 55 or go earlier.
- No "25× spending" target. Look at it the other way round: what the money allows, then check the budget fits comfortably.
- Know when you can reduce or stop investing and still retire on time. You may work until 55 for the rule of 55 while investing little or nothing.
- Social Security from about 62; required distributions in your 70s.

**Shared rules**
- Everything is in **today's dollars**, so income and spending rise with inflation without changing on screen. Returns are **after inflation**.
- One retirement engine in `PerFi.Application`, extending the existing projection services: pure, deterministic calculations; tax and limit tables kept as data by year; random numbers seeded; covered by hand-calculated tests.
- Counts invested accounts only. Home equity and cash are excluded unless you decide otherwise.
- Show which assumptions produced a result.

### R0. Retirement assumptions
- **Screens:** Settings → Profile → Taxes and Social Security, where the amount and start age can be edited; inputs on the retirement tabs.
- **Data:** one record per user: filing status, state, Social Security amount and start age, plan-to age (default 95), return before and after retiring, volatility before and after, withdrawal rate (default 4%), bracket to fill, assumed basis share (default 60%, for L5). Retirement age, inflation and salary raise already exist.
- **Social Security default:** the average retired-worker benefit, $2,071 a month ($24,852 a year) for 2026, from age 62. It is not reduced for claiming at 62, so change it once you check your own estimate at ssa.gov.
- **Tax:** federal only for now.

### R1. Retirement budget
- **Your notes:** plan spending in each transaction category.
- **Screens:** Retirement → Budget: income at retirement (before tax, federal tax, after tax), budget, surplus or shortfall, share of income used; table by group and category with **today** (last 12 months) and **retired** (editable).
- **Data:** budget item: category (or a name for extra lines such as health insurance), yearly amount, optional start and end age.
- **Rules:** defaults come from the last 12 months; you edit them. Loan payments can drop to zero; health insurance runs from retirement to 65.
- **Note:** "today" is only complete once 12 months of transactions exist (or L9 supplies them).

### R2. What if
- **Screens:** Retirement → Overview → What if.
- **Inputs:** retire age; contributions follow the plan or a custom monthly amount; age to stop investing; yearly spending (blank = budget); allocation plan on or off; return before and after retiring.
- **Outputs:** invested at retirement, withdrawal-rate income, salary then, income vs salary, chart by age past retirement, year by year (added, growth, withdrawn, tax, balance).
- **Rules:** "Follow my plan" uses plan rows until the stop age or retirement. Percentages grow with salary. Flat dollar amounts lose value to inflation unless they have a yearly increase.
- **Data:** optional saved scenarios.

### R3. Stop investing
- **Screens:** Retirement → Overview → Stop investing; Home Retirement card.
- **Outputs:** earliest age to stop and still **cover the budget**, and to **match salary**; chart of value at retirement by stop age with both lines.
- **Rules:** budget need = before-tax income that leaves the budget after tax ÷ withdrawal rate. Salary need = salary at retirement ÷ withdrawal rate.
- **Later idea:** the smallest yearly amount needed from a given age, and keeping the employer match.

### R4. Retire age
- **Screens:** Retirement → Retire age: ages side by side (50, 52, 54, 55, 57, 60 and yours).
- **Rows:** invested, income, salary then, income vs salary, rule of 55, years to 59½, money reachable without penalty, money needed until 59½, covered or short, penalties, years under budget. Chart of reachable money (taxable, Roth contributions, 401k by rule of 55).
- **Rules:** the rule of 55 covers only the 401k of the employer you leave; rolling it into an IRA loses it. Roth contributions (not earnings) can come out early.

### R5. Withdrawals
- **Screens:** Retirement → Withdrawals: order, bracket to fill, optional Roth conversion, orders compared (lifetime tax, penalties, money left, years under budget), balances at retirement, chart and table by age and source.
- **Orders:**

| Order | Sequence |
|---|---|
| Fill tax bracket | Pre-tax up to the bracket top, then taxable, then Roth |
| 401k first | Pre-tax, taxable, Roth |
| Taxable first | Taxable, pre-tax, Roth |
| Proportional | All three by size |

- **Rules:** no order is assumed best; compare them. Before 59½ without the rule of 55: taxable, Roth contributions, pre-tax last with penalty. HSA pays medical costs first. Required distributions come out first, and any excess is reinvested. Tax covers ordinary income, long-term gains and the taxable part of Social Security. Low-income years between 55 and Social Security suit conversions.
- **A year is "under budget"** when the accounts cannot pay the full spending.
- **Later:** your own order per age range; state tax.

### R6. Monte Carlo
- **Your notes:** be confident the money lasts for life before retiring.
- **Screens:** Retirement → Simulations. Change any inputs, then **Calculate**. Changed inputs mark the old results.
- **Inputs:** runs (100–10,000), retire age, plan-to age, spending, returns and volatility before and after or the allocation plan, crash in the first retired year, spend less after a down year, Social Security age and amount, order, bracket, Roth conversion.
- **Outputs:** success rate; 10th, 50th and 90th percentile ending balances and a chart by age; orders compared; one run year by year (return, growth, added, withdrawn, tax, balance) at each percentile.
- **Rules:** success = share of runs with no year under budget. At the 10th percentile, 9 in 10 runs end higher. Compare orders on the same random paths.
- **Code:** measure run time early; past the BFF's 15 seconds it needs a background job or a longer timeout for this route.
- **Data:** optional saved results.
- **Could add:** historical return sequences, variable inflation, longevity, health cost inflation, one-off expenses, part-time income, state tax, reduced Social Security, spending guardrails, selling or downsizing the home.

### Also to consider
- Health insurance subsidies change with taxable income, including conversions.
- Medicare premiums rise with higher income.
- Substantially equal periodic payments are another way to avoid the penalty.
- Rolling a 401k into a Traditional IRA would make part of each later backdoor conversion taxable (pro-rata rule).

### Mockup simplifications
Whole years, single filer, federal tax only, half of each taxable withdrawal treated as gain, 85% of Social Security taxable, 60% of today's Roth balances reachable, both IRAs treated as Roth money, simplified required distributions, $3,000 yearly medical from the HSA, normally distributed returns, no 5-year rule for conversions made in retirement. The real engine replaces these, except that basis follows L5 and the Traditional IRA follows its tax setting.

---

## Tax and benefit rules to confirm

Check each against the current source before coding; amounts change yearly.

| Rule | Source |
|---|---|
| 10% extra tax on most withdrawals before 59½ | [IRS](https://www.irs.gov/taxtopics/tc558) |
| Rule of 55: leave the employer in or after the year you turn 55. 401k only, not IRA | [IRS](https://www.irs.gov/retirement-plans/plan-participant-employee/retirement-topics-exceptions-to-tax-on-early-distributions) |
| Substantially equal periodic payments avoid the penalty | [IRS](https://www.irs.gov/retirement-plans/plan-participant-employee/retirement-topics-exceptions-to-tax-on-early-distributions) |
| Each Roth conversion has a 5-year wait; the 10% penalty applies only to the part that was taxed when converted | [IRS Pub. 590-B](https://www.irs.gov/publications/p590b) |
| Required distributions from age 73; none for the owner of a Roth IRA or Roth 401k | [IRS](https://www.irs.gov/retirement-plans/retirement-plan-and-ira-required-minimum-distributions-faqs) |
| Required distributions start at 75 if born 1960 or later | Confirm |
| 2026 federal brackets (single): 12% over $12,400, 22% over $50,400, 24% over $105,700; standard deduction $16,100 | [IRS](https://www.irs.gov/newsroom/irs-releases-tax-inflation-adjustments-for-tax-year-2026-including-amendments-from-the-one-big-beautiful-bill) |
| 2026 long-term gains (single): 0% to $49,450, 15% to $545,500 | [IRS Rev. Proc. 2025-32](https://www.irs.gov/pub/irs-drop/rp-25-32.pdf) |
| Social Security: earliest 62, full 67 if born 1960 or later, grows until 70; how much is taxable | Confirm |
| Average retired-worker benefit for 2026: $2,071 a month | Confirm at ssa.gov |
| 2026 limits under 50: 401k $24,500 (Traditional and Roth together), IRA $7,500 (all IRAs together) | [IRS](https://www.irs.gov/newsroom/401k-limit-increases-to-24500-for-2026-ira-limit-increases-to-7500) |
| 2026 HSA limit: $4,400 self-only (yours), employer money included | [IRS Pub. 969](https://www.irs.gov/publications/p969) |
