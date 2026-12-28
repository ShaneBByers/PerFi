# PerFi roadmap v2

> **History.** Much of this is now built. What is left is in [roadmap-v3.md](./roadmap-v3.md).

What is left to build. It replaces [roadmap.md](./roadmap.md), which is kept as history. IDs are unchanged.

Built so far: the new UI (P1), L1, L2, L3, L6 (except PDF import), L7, L12 (plan only), R0 (main fields), R1, R2 (without saved scenarios or penalties) and R3.

Each section is written so an implementation plan can be made from it on its own. It is a specification, not a plan.

- **Design:** [mockups/v4](./mockups/v4/index.html), **All features** view.
- **Mockup math is illustrative.** Where this document and the mockup disagree, this document wins.
- **Data notes are suggestions.** Finalise each one together with its migration.

## Contents

1. [Overview](#overview)
2. [Left over from built features](#left-over-from-built-features)
3. [Features not started](#features-not-started)
4. [Retirement](#retirement)
5. [Rules for every phase](#rules-for-every-phase)
6. [Current code](#current-code)
7. [Known issues](#known-issues)
8. [Tax and benefit rules](#tax-and-benefit-rules)

## Overview

| ID | Feature | DB change | Needs first |
|---|---|---|---|
| L5 | [Estimated cost basis](#l5-estimated-cost-basis) | No | R0 basis share |
| R4 | [Retire age](#r4-retire-age) | No | L5, R2 penalties |
| R5 | [Withdrawals](#r5-withdrawals) | Yes (assumptions) | L5 |
| R6 | [Monte Carlo](#r6-monte-carlo) | Yes (volatility) | R5 |
| L11 | [Market prices and watchlist](#l11-market-prices-and-watchlist) | Yes | — |
| L9 | [Plaid connections](#l9-plaid-connections) (deferred) | Yes | — |
| L10 | [Credit card statements](#l10-credit-card-statements) (deferred) | Yes | L9 |
| L13 | [CSV import](#l13-csv-import) (deferred) | Maybe | — |

Suggested order: paycheck and Update gaps, R2 penalties, L5, R4, R5, R6, then L11. **Deferred**, probably last: L9, L10, L13.

---

## Left over from built features

### L6. Paycheck
- **Payslip PDF import.** **Import payslip** fills the Update boxes for you to check. Read the PDF's text first; use OCR only if it is an image. Process it on your own server, send it to no outside service and keep no copy. Planning needs a sample with personal details removed, kept out of the repository.
- **Editing gaps.** Savings → Paycheck edits gross and deductions only. A paycheck's date or type cannot be changed there, and its contributions are edited under Contributions → Entries. A contribution saved on its own cannot be linked to a paycheck later.

### L7. Goals
- More measures than net worth, all investments and retirement accounts (for example HSA, or a debt paid off).

### L12. Allocation plan
- Actual stock share per account (typed, or from L9 holdings) and a **time to rebalance** flag against the plan.
- Stock and bond **volatility**, needed by R6.

### R0. Retirement assumptions
- Still missing: filing status, state, tax bracket to fill (R5), assumed basis share (default 60%, L5), volatility (R6).
- **Data:** add columns to `RetirementAssumptions`; edit on Settings → Profile → Taxes and Social Security.

### R2. What if
- Saved scenarios. **Data:** a scenario per user holding the What if inputs; empty values mean "use the plan or budget".
- The 10% penalty before 59½ and the rule of 55. **Until then, early retirement results are too favourable.**
- Withdrawal order, Roth conversions, required distributions, HSA medical spending, state tax. These arrive with R5.

### R3. Stop investing
- The smallest yearly amount needed from a given age, keeping the employer match.

### Update
- Balances, paycheck and contributions save as several requests. A paycheck and its contributions already save together; an all-or-nothing save of everything needs one endpoint and one transaction.

---

## Features not started

### L5. Estimated cost basis
- **Goal:** know roughly how much money can be reached without tax or penalty.
- **Your notes:** roughly correct is enough; use whatever data is available.
- **No typing and no new tables.** Calculated from entries and contributions:

| Money | Estimate |
|---|---|
| Roth, reachable | Assumed share of the Roth balances at your first entry + your own contributions since to accounts with tax **Roth** |
| Taxable cost basis | Assumed share of the **Taxable** balances at your first entry + your contributions since |

- The assumed share defaults to 60% and is editable (R0). Never estimate more than the current balance.
- **Rules:** converted backdoor money counts like a contribution, because the 5-year penalty applies only to the part taxed at conversion. Roth 401k contributions assume you roll that account into the Roth IRA when you leave.
- **Screens:** used by R4–R6, labelled as an estimate.

### L9. Plaid connections
- **Status:** deferred, probably last.
- **Your notes:** connect to as many institutions as possible, so entries and transactions arrive automatically. Manual entry stays.
- **Screens:** Update rows show **Synced** (read only) or **Connect**. Spending → Transactions → Bank connections. Settings → Accounts → Source.
- **Data:** connection (institution, item id, **encrypted** access token, status, last sync, sync cursor); link from Account to external account; external id and pending flag on Transaction; payee → category rules; transfer marker.
- **Code:** a provider interface in Application with manual and Plaid implementations in `Infrastructure`; Plaid Link needs JavaScript interop in Blazor.
- **Plaid products:** Balance, Transactions (`/transactions/sync`), Investments (holdings and transactions; could record contributions and allocation), Liabilities (card statements; US and Canada).
- **Rules:**
  - A card payment from checking is a **transfer**, not spending.
  - Imported transactions must not duplicate manual ones.
  - Synced balances fill a draft that you confirm on Update.
  - Tokens are never logged, sent to the browser or written to backups.
- **When picked up:** check institution support and pricing, where PerFi is hosted (webhooks need a public address) and how to store the encryption key.

### L10. Credit card statements
- **Status:** deferred with L9.
- **Your notes:** most spending goes on cards, paid in full from checking the next month.
- **Screens:** Spending → Cards: statement balance, due date, paid from, checking after payment, current balance including new charges, charged this month.
- **Data:** card statement: account, statement date, due date, statement balance, minimum payment (from L9).
- **Rules:** spending still counts on the transaction date. This screen is about cash timing only.

### L11. Market prices and watchlist
- **Your notes:** pull S&P 500 and FXAIX changes daily, track other symbols, and see how much movement is the market rather than contributions.
- **Screens:** Net Worth → Markets: table (symbol, name, price, day, range, trend, remove), add a symbol, price chart (1M, 6M, YTD, 1Y, 5Y), **vs my investments**. Investments tab strip: watched symbols and "your estimate today".
- **Data:** watched symbol (per user: symbol, name, order); daily price (shared: symbol, date, close, adjusted close).
- **Code:** provider interface in Application, HTTP client in `Infrastructure`, daily fetch plus backfill when a symbol is added. Key in local configuration.
- **Rules:**
  - "vs my investments" compares percent change with contributions removed (time-weighted), from your first entry.
  - Use adjusted close so dividends count.
  - "Estimate today" = invested × FXAIX day change, labelled as an estimate.
  - A mutual fund has one price a day.
- **Research before planning:** the price provider. Index data such as the S&P 500 may need a licence; a fund or ETF that tracks it avoids that.

### L13. CSV import
- **Status:** deferred.
- **Your notes:** a later fallback for institutions Plaid cannot reach.
- **Behaviour:** upload, map columns (remembered per institution), preview, skip duplicates, assign categories. Transactions first, then balances.

---

## Retirement

**Your notes:**
- Retire around 55 with about the same income as your salary then, to spend on travel and experiences.
- 4% withdrawal rate. Manage tax brackets and penalties, pulling from different accounts.
- Decide whether to wait for the rule of 55 or go earlier.
- No "25× spending" target: see what the money allows, then check the budget fits comfortably.
- Know when you can reduce or stop investing and still retire on time.
- Social Security from about 62; required distributions in your 70s.

**Shared rules**
- Everything is in **today's dollars**. Returns are **after inflation**.
- One engine, `PerFi.Application/Services/Retirement`: pure, deterministic, tax tables as data, random numbers seeded, covered by hand-calculated tests.
- Counts invested accounts only. Home equity, checking and savings are excluded.
- Show which assumptions produced a result.

**How the engine works now**
- Yearly steps ending on birthdays; the first is partial. Growth, then contributions, at the end of each step.
- Returns blend the stock and bond assumptions by the allocation step for the age. No steps means all stocks.
- Contributions follow plan rows on paydays, or a custom monthly amount split like the plan.
- Money is held as pre-tax, tax-free (Roth and HSA) and taxable pots, and withdrawn from all in proportion.
- Each retired year takes enough before tax to leave the budget after federal tax and Social Security. With no budget it takes the withdrawal rate of the value at retirement.
- Half of each taxable withdrawal is treated as long-term gain. HSA withdrawals are assumed to be medical.
- No early-withdrawal penalty, required distributions or age 65+ extra deduction.
- Accounts with no tax treatment count as pre-tax and are flagged.

### R4. Retire age
- **Screens:** Retirement → Retire age: ages side by side (50, 52, 54, 55, 57, 60 and yours).
- **Rows:** invested, income, salary then, income vs salary, rule of 55, years to 59½, money reachable without penalty, money needed until 59½, covered or short, penalties, years under budget. Chart of reachable money (taxable, Roth contributions, 401k by rule of 55).
- **Rules:** the rule of 55 covers only the 401k of the employer you leave; rolling it into an IRA loses it. Roth contributions (not earnings) can come out early.

### R5. Withdrawals
- **Screens:** Retirement → Withdrawals: order, bracket to fill, optional Roth conversion, orders compared (lifetime tax, penalties, money left, years under budget), balances at retirement, chart and table by age and source.

| Order | Sequence |
|---|---|
| Fill tax bracket | Pre-tax up to the bracket top, then taxable, then Roth |
| 401k first | Pre-tax, taxable, Roth |
| Taxable first | Taxable, pre-tax, Roth |
| Proportional | All three by size (what the engine does now) |

- **Rules:** no order is assumed best; compare them. Before 59½ without the rule of 55: taxable, Roth contributions, pre-tax last with penalty. HSA pays medical costs first. Required distributions come out first and any excess is reinvested. Tax covers ordinary income, long-term gains and the taxable part of Social Security. Low-income years before Social Security suit conversions.
- **A year is "under budget"** when the accounts cannot pay the full spending.
- **Code:** split the tax-free pot into Roth and HSA, and track Roth contributions and taxable basis (L5).
- **Later:** your own order per age range; state tax.

### R6. Monte Carlo
- **Your notes:** be confident the money lasts for life before retiring.
- **Screens:** Retirement → Simulations. Change inputs, then **Calculate**. Changed inputs mark the old results.
- **Inputs:** runs (100–10,000), retire age, plan-to age, spending, returns and volatility or the allocation plan, crash in the first retired year, spend less after a down year, Social Security age and amount, order, bracket, Roth conversion.
- **Outputs:** success rate; 10th, 50th and 90th percentile ending balances and a chart by age; orders compared; one run year by year at each percentile.
- **Rules:** success = share of runs with no year under budget. At the 10th percentile, 9 in 10 runs end higher. Compare orders on the same random paths.
- **Code:** measure run time early; past the BFF's 15 seconds it needs a background job or a longer timeout for this route.
- **Data:** volatility assumptions; optional saved results.
- **Could add:** historical return sequences, variable inflation, longevity, health cost inflation, one-off expenses, part-time income, state tax, reduced Social Security, spending guardrails, selling or downsizing the home.

### Also to consider
- Health insurance subsidies change with taxable income, including conversions.
- Medicare premiums rise with higher income.
- Substantially equal periodic payments are another way to avoid the penalty.
- Rolling a 401k into a Traditional IRA would make part of each later backdoor conversion taxable (pro-rata rule).

### Mockup simplifications
Whole years, single filer, federal tax only, half of each taxable withdrawal treated as gain, 85% of Social Security taxable, 60% of today's Roth balances reachable, both IRAs treated as Roth money, simplified required distributions, $3,000 yearly medical from the HSA, normally distributed returns, no 5-year rule for retirement conversions. The real engine replaces these; basis follows L5 and each account follows its tax setting.

---

## Rules for every phase

### How the app is used
Every two weeks, on an iPad in landscape with a keyboard: update balances, then the paycheck and contributions. Balances nearly always change. The paycheck and contributions are almost always the same as last time. You are the only user.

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
- Clicking or tabbing into a box selects all of it.

### Savings accounts
The savings kind (your HYSAs) is emergency money meant to sit untouched.
- Never in the savings rate, invested totals or retirement money.
- Never merged with checking.
- No prominent space: collapsed or a footnote.
- Not in milestones or Upcoming.

### Account kinds

| Kind | Group |
|---|---|
| 401k, IRA | Retirement accounts |
| HSA | HSA |
| Brokerage | Brokerage |
| Asset | Assets |
| Mortgage, Loan, Credit card | Debt |
| Checking | Checking |
| Savings | Savings |
| Other | Other accounts |

- **Invested** = 401k, IRA, HSA and Brokerage. **Retirement accounts** = 401k and IRA.
- Kind and tax treatment (pre-tax, Roth, HSA, taxable or none) are set per account in Settings. Nothing is guessed from names.
- A closed account counts as 0 from its closed date and is hidden from Update, Plan and Settings lists by default.

### Contributors

| Contributor | Counts as |
|---|---|
| Self | You |
| Employer | Employer |
| Other | Neither |

"Other" stays out of You, Employer, both savings rates and invested totals. It counts toward balances and is subtracted when working out Market.

### Paychecks
- One paycheck has many contributions; one-off contributions (such as a savings transfer) have none.
- Your 401k and HSA contributions linked to a paycheck are payroll deductions. Other linked contributions of yours come out of take-home. Employer money is not part of gross.
- Take-home = gross − deductions − payroll contributions. It is not stored.
- Copying uses the last regular paycheck. A bonus is never copied.

### Definitions

| Term | Meaning |
|---|---|
| Entry | One balance update (`FinanceSnapshot`) |
| Value on a date | The last entry on or before it. No interpolation |
| Year start | The last entry of the previous year, or the first entry ever |
| Change over N | Latest entry against the Nth entry before it |
| You, Employer, Other | Contributions dated after the earlier entry and on or before the later one |
| Market | Change in invested balances − You − Employer − Other |
| Savings rate | Your invested contributions (or yours plus employer) ÷ gross pay |
| Gross pay | Recorded regular paycheck for each payday, otherwise the salary estimate, plus recorded bonuses |
| Full year | Recorded contributions + plan amounts for paydays after the last entry |
| Pace | Average change per entry over the last 26 entries |
| Spending "usual" | Average of the previous 3 months |

**Backdoor Roth conversion: record nothing.** Market is worked out with both IRAs combined, so the two moves cancel.

### Engineering
- **All money math lives in `PerFi.Application` and `PerFi.Domain`** and reaches the UI ready to draw. The Update page preview is the one exception.
- What-if and simulations: the UI sends inputs, the API returns results.
- The BFF forwards any path to the API and cancels calls after **15 seconds**.
- Keep the schema normalized. Owner is stored once: on a row, or through its parent.
- Fixed choices are C# enums with a matching lookup table.
- Add migrations on top of the existing ones. Test them on a local copy first.
- Every database change also updates the console backup (`PerFi.Console/Backup`): export, import and reset, with a new schema version. Older files keep importing.
- Add focused tests for new calculations and endpoints.
- Never put real financial data, tokens or keys in code, tests, logs or documentation.

---

## Current code

| Area | What exists |
|---|---|
| Entities | Account, Institution, FinanceSnapshot, AccountBalance, Contribution, AccountContributionPlan, SalaryProgression, UserConfiguration, Transaction, TransactionCategory, TransactionCategoryGroup, Goal, RetirementAssumptions, AllocationStep, CategoryBudget, ExtraExpense, Paycheck, PaycheckDeduction |
| Account | name, institution, order, kind, tax treatment, closed date |
| Lookup tables | AccountKinds, TaxTreatments, ContributorTypes, PayCycleTypes, GoalMeasures, PaycheckTypes, DeductionTypes |
| User configuration | birth date, pay cycle, reference pay date, salary raise %, inflation %, retirement age, two savings rate goals |
| Screen APIs | `api/home`, `api/update/form`, `api/networth/*`, `api/savings/{contributions,paycheck,plan}`, `api/spending/summary`, `api/progress/*`, `api/goals`, `api/paychecks`, `api/retirement/{overview,whatif,settings,assumptions,allocation,budget}` |
| Calculations | `PerFi.Application/Services/Insights` (one calculator per screen), `Services/Retirement` (engine, federal tax, budget), `Services/Projection` (paydays, salary and plan amounts) |
| Read models | `PerFi.Domain/Entities/Insights` |
| UI | `PerFi.Blazor/Pages` (one folder per section), `Components`, SVG charts in `Components/Charts` |
| Backup | Schema 1.9; imports 1.1 and later |
| Example data | `PerFi.Console/ExampleData/ui_example_backup.json` (made up) |

Behaviour to know:
- Income is a positive transaction, spending a negative one.
- 2027 limits: only the HSA is entered. Add 401k and IRA to `ContributionLimits` when the IRS publishes them.
- Contribution limits are under-50 figures; HSA is self-only coverage.
- Tests create the schema with `EnsureCreated`, so migrations are only verified against SQL Server.
- The console's local settings name a different database from the API's. Override the connection string when running it against the API's copy.
- Backup import matches transaction categories by name, so two groups should not share a category name.

## Known issues

| Issue | Effect | Where |
|---|---|---|
| `bulk-update-cells` opens its own transaction while connection retries are on | Always fails on SQL Server. History saves each changed entry with `PUT` instead | `FinanceSnapshotRepository` |
| The BFF writes a body on `204` responses | Saves work, but the connection is cut and the BFF logs an error | `PerFi.Blazor.BFF` |
| Creating an institution puts the whole object into the `Location` header | None in the UI, which ignores it | `InstitutionsController` |
| The database health check does not trust the local certificate | Container shows unhealthy but works | `docker-compose.yml` |

## Tax and benefit rules

Amounts change yearly. Check each against the current source before coding.

| Rule | Source | Status |
|---|---|---|
| 2026 federal brackets (single), standard deduction $16,100 | [IRS Rev. Proc. 2025-32](https://www.irs.gov/pub/irs-drop/rp-25-32.pdf) | In `FederalTax` |
| 2026 long-term gains (single): 0% to $49,450, 15% to $545,500 | [IRS Rev. Proc. 2025-32](https://www.irs.gov/pub/irs-drop/rp-25-32.pdf) | In `FederalTax` |
| Taxable Social Security: base $25,000 and $34,000, not indexed | [IRS Pub. 915](https://www.irs.gov/publications/p915) | In `FederalTax`; kept flat in today's dollars, which slightly understates tax over time |
| 2026 limits under 50: 401k $24,500, IRA $7,500, HSA $4,400 self-only | [IRS](https://www.irs.gov/newsroom/401k-limit-increases-to-24500-for-2026-ira-limit-increases-to-7500), [Pub. 969](https://www.irs.gov/publications/p969) | In `ContributionLimits` |
| Average retired-worker benefit for 2026: $2,071 a month | ssa.gov | Not a default; Social Security starts at $0 until you set it |
| 10% extra tax on most withdrawals before 59½ | [IRS](https://www.irs.gov/taxtopics/tc558) | R2, R4, R5 |
| Rule of 55: leave the employer in or after the year you turn 55. 401k only | [IRS](https://www.irs.gov/retirement-plans/plan-participant-employee/retirement-topics-exceptions-to-tax-on-early-distributions) | R4, R5 |
| Substantially equal periodic payments avoid the penalty | Same page | R5 |
| Each Roth conversion has a 5-year wait; the penalty applies only to the taxed part | [IRS Pub. 590-B](https://www.irs.gov/publications/p590b) | R5 |
| Required distributions from age 73; none for a Roth IRA or Roth 401k | [IRS](https://www.irs.gov/retirement-plans/retirement-plan-and-ira-required-minimum-distributions-faqs) | R5 |
| Required distributions start at 75 if born 1960 or later | Confirm | R5 |
| Social Security: earliest 62, full 67 if born 1960 or later, grows until 70 | Confirm | R5 |
