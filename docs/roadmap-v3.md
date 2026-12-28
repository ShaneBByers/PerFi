# PerFi roadmap v3

What is left to build. It replaces [roadmap-v2.md](./roadmap-v2.md), which is kept as history. IDs are unchanged.

Built so far: the new UI (P1), L1, L2, L3, L5, L6 (except PDF import), L7, L12 and R0–R6, plus saving an Update in one request.

Each section is written so an implementation plan can be made from it on its own. It is a specification, not a plan.

- **Design:** [mockups/v4](./mockups/v4/index.html), **All features** view.
- **Mockup math is illustrative.** Where this document and the mockup disagree, this document wins.
- **Data notes are suggestions.** Finalise each one together with its migration.

## Contents

1. [Overview](#overview)
2. [Release of the latest work](#release-of-the-latest-work)
3. [Left over from built features](#left-over-from-built-features)
4. [Features not started](#features-not-started)
5. [Retirement](#retirement)
6. [Rules for every phase](#rules-for-every-phase)
7. [Current code](#current-code)
8. [Tax and benefit rules](#tax-and-benefit-rules)

## Overview

| ID | Item | DB change | Needs first |
|---|---|---|---|
| — | [Contribution limits](#contribution-limits) | No | 2027 figures from the IRS, for that part only |
| L11 | [Market prices and watchlist](#l11-market-prices-and-watchlist) | Yes | A price provider |
| L6 | [Payslip PDF import](#l6-paycheck) | No | A sample payslip |
| — | [Retirement screen details](#retirement-screen-details) (optional) | No | — |
| — | [Retirement extras](#retirement-extras) (optional) | Some | — |
| L7 | [All debt paid off goal](#l7-goals) (optional) | Yes (lookup row) | — |
| L9 | [Plaid connections](#l9-plaid-connections) (deferred) | Yes | — |
| L10 | [Credit card statements](#l10-credit-card-statements) (deferred) | Yes | L9 |
| L13 | [CSV import](#l13-csv-import) (deferred) | Maybe | — |

Suggested order: contribution limits, L11, then payslip import. **Deferred**, probably last: L9, L10, L13.

---

## Release of the latest work

Remove this section once done.

- Commit the changes.
- Run `scripts/migrate-remote-db.sh` (after `az login`), then deploy the API, BFF and UI together.
- Settings → Profile: **Full match** 5, medical cost per year, state tax rate. They start empty or 0.
- Settings → Accounts: **Stocks %** for each invested account.
- Set the backdoor Traditional IRA's tax type to **Roth**, if it holds no other money.

---

## Left over from built features

### Contribution limits
- Retirement projections and the smallest yearly amount do not stop at the IRS limits, so they can count more than you are allowed to put in.
- Add the 2027 401k and IRA limits to `ContributionLimits` when the IRS publishes them. Only the HSA is entered.
- Limits are under-50 figures with self-only HSA coverage. Catch-up amounts from 50 are not included.

### L6. Paycheck
- **Payslip PDF import.** **Import payslip** fills the Update boxes for you to check. Read the PDF's text first; use OCR only if it is an image. Process it on your own server, send it to no outside service and keep no copy. Planning needs a sample with personal details removed, kept out of the repository.
- Update has no button or **Planned** mark for it yet.

### L7. Goals
- Possible later measure: all debt paid off.

### L12. Allocation plan
- Stock share is typed per account in Settings. Holdings from L9 could fill it in.

### Retirement screen details
The mockup shows these and the app does not. Only the Retirement screens have been compared this closely.

| Screen | Missing |
|---|---|
| Overview, Simulations | Chart markers for 59½, Social Security and required distributions (Overview marks only retirement) |
| Overview | What if: a switch for using the allocation plan |
| Withdrawals | Social Security in the chart and table; a **Retire at** box; row marks for required distributions and rule of 55; **Least tax** mark and **Use** button on the orders compared |
| Simulations | Typical lifetime tax in the orders compared; growth and contributions in the single run |
| Allocation | **Use in projections** switch; volatility in the chart values |

### Retirement extras
Left out on purpose; pick any later.

- **Spending and income:** part-time income, one-off expenses, spending guardrails, health cost inflation, selling or downsizing the home.
- **Tax and accounts:** your own withdrawal order per age range, substantially equal periodic payments, health insurance subsidies, Medicare surcharges, state tax brackets instead of a flat rate.
- **Social Security:** a reduced benefit, and an amount that follows the claiming age. Today you type the yearly amount.
- **Simulations:** historical return sequences, variable inflation, random lifespan, saved results.

---

## Features not started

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

Built. Kept here because anything added must follow it.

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

**How the engine works**
- Yearly steps ending on birthdays; the first is partial. Growth, then contributions or withdrawals, at the end of each step.
- Returns blend the stock and bond assumptions by the allocation step for the age. No steps means all stocks.
- Contributions follow plan rows on paydays, or a custom monthly amount split like the plan.
- Pots: current 401k (any open 401k with a plan), other pre-tax, Roth (contributions, conversions, earnings), HSA and taxable with its cost basis. The starting basis is estimated (L5): the assumed share of each balance when first entered, plus your own contributions since, never more than the balance now.
- Each retired year takes enough to leave the budget after federal tax, a flat state tax (not on Social Security), penalties and Social Security. With no budget it takes the withdrawal rate of the value at retirement.
- 10% penalty before 59½ (half in the year you turn 59); penalty-free money is spent first. The rule of 55 covers the current 401k when retiring at 55 or later.
- Required distributions from 73 (75 if born 1960 or later); any excess is invested again.
- The HSA pays medical costs first (part of spending, not extra). Other HSA use is a last resort, taxed, plus 20% before 65.
- Withdrawal orders: fill tax bracket (default), 401k first, taxable first, proportional. Optional Roth conversions from retirement until Social Security starts, each with a 5-year wait.
- Married filing jointly changes only the tax tables.
- **A year is "under budget"** when the accounts cannot pay the full spending.
- Accounts with no tax treatment count as pre-tax and are flagged.
- The Traditional IRA used for backdoor Roth should be set to **Roth**.

**Simplifications**
- A Roth 401k is assumed to be rolled into the Roth IRA.
- Roth earnings are tax-free after 59½; the 5-year account rule is not checked.
- Dividends and interest in taxable accounts are not taxed yearly.

**Screens**
- **Overview:** projection, What if with saved scenarios, stop investing age, smallest yearly amount from an age (keeping the employer match).
- **Retire age:** 50, 52, 54, 55, 57, 60 and yours, with money reachable before 59½.
- **Budget**, **Withdrawals** (orders compared, save as default), **Allocation** (actual vs plan, rebalance flag beyond 5 points).
- **Simulations:** lognormal yearly returns (typed return is the median year), stocks and bonds independent, seeded so the same inputs give the same answer. A first-year crash applies to stocks only.

### Also to consider
- Health insurance subsidies change with taxable income, including conversions.
- Medicare premiums rise with higher income.
- Rolling a 401k into a Traditional IRA would make part of each later backdoor conversion taxable (pro-rata rule).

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
- SQL Server connection retries are on, so an explicit transaction must run inside the execution strategy (`IUnitOfWork`).
- Add migrations on top of the existing ones. Test them on a local copy first.
- Every database change also updates the console backup (`PerFi.Console/Backup`): export, import and reset, with a new schema version. Older files keep importing.
- Add focused tests for new calculations and endpoints.
- Never put real financial data, tokens or keys in code, tests, logs or documentation.

---

## Current code

| Area | What exists |
|---|---|
| Entities | Account, Institution, FinanceSnapshot, AccountBalance, Contribution, AccountContributionPlan, SalaryProgression, UserConfiguration, Transaction, TransactionCategory, TransactionCategoryGroup, Goal, RetirementAssumptions, AllocationStep, RetirementScenario, CategoryBudget, ExtraExpense, Paycheck, PaycheckDeduction |
| Account | name, institution, order, kind, tax treatment, closed date, stock share |
| Lookup tables | AccountKinds, TaxTreatments, ContributorTypes, PayCycleTypes, GoalMeasures, PaycheckTypes, DeductionTypes, FilingStatuses, WithdrawalOrders, RothConversionModes |
| User configuration | birth date, pay cycle, reference pay date, salary raise %, inflation %, retirement age, two savings rate goals |
| Screen APIs | `api/home`, `api/update`, `api/update/form`, `api/networth/*`, `api/savings/{contributions,paycheck,plan}`, `api/spending/summary`, `api/progress/*`, `api/goals`, `api/paychecks`, `api/retirement/{overview,whatif,scenarios,smallest,ages,withdrawals,simulate,settings,assumptions,allocation,budget}` |
| Calculations | `PerFi.Application/Services/Insights` (one calculator per screen), `Services/Retirement` (engine, withdrawals, federal tax, simulation, budget), `Services/Projection` (paydays, salary and plan amounts) |
| Read models | `PerFi.Domain/Entities/Insights` |
| UI | `PerFi.Blazor/Pages` (one folder per section), `Components`, SVG charts in `Components/Charts` |
| Backup | Schema 2.0; imports 1.1 and later |
| Example data | `PerFi.Console/ExampleData/ui_example_backup.json` (made up) |

Behaviour to know:
- Income is a positive transaction, spending a negative one.
- `POST api/update` saves the entry, paychecks and contributions in one transaction. A resend with the same save ID does nothing.
- Tests create the schema with `EnsureCreated`, so migrations are only verified against SQL Server.
- The console's local settings name a different database from the API's. Override the connection string when running it against the API's copy.
- Backup import matches transaction categories by name, so two groups should not share a category name.

## Tax and benefit rules

Amounts change yearly. Check each against the current source before coding.

| Rule | Source | Status |
|---|---|---|
| 2026 federal brackets, standard deduction $16,100 single and $32,200 joint | [IRS Rev. Proc. 2025-32](https://www.irs.gov/pub/irs-drop/rp-25-32.pdf) | In `FederalTax` |
| 2026 extra deduction from 65: $2,050 single, $1,650 joint | [IRS Rev. Proc. 2025-32](https://www.irs.gov/pub/irs-drop/rp-25-32.pdf) | In `FederalTax`; the temporary senior deduction is left out |
| 2026 long-term gains: 0% to $49,450 single ($98,900 joint), 15% to $545,500 ($613,700) | [IRS Rev. Proc. 2025-32](https://www.irs.gov/pub/irs-drop/rp-25-32.pdf) | In `FederalTax` |
| Taxable Social Security: base $25,000 and $34,000 single, $32,000 and $44,000 joint, not indexed | [IRS Pub. 915](https://www.irs.gov/publications/p915) | In `FederalTax`; kept flat in today's dollars, which slightly understates tax over time |
| 2026 limits under 50: 401k $24,500, IRA $7,500, HSA $4,400 self-only | [IRS](https://www.irs.gov/newsroom/401k-limit-increases-to-24500-for-2026-ira-limit-increases-to-7500), [Pub. 969](https://www.irs.gov/publications/p969) | In `ContributionLimits` |
| 2026 catch-up from 50: 401k $8,000 ($11,250 at 60–63), IRA $1,100 | [IRS](https://www.irs.gov/retirement-plans/cola-increases-for-dollar-limitations-on-benefits-and-contributions) | Not built |
| Average retired-worker benefit for 2026: $2,071 a month | ssa.gov | Not a default; Social Security starts at $0 until you set it |
| 10% extra tax on most withdrawals before 59½ | [IRS](https://www.irs.gov/taxtopics/tc558) | In `Withdrawals` |
| 20% extra tax on non-medical HSA withdrawals before 65 | [IRS Pub. 969](https://www.irs.gov/publications/p969) | In `Withdrawals` |
| Rule of 55: leave the employer in or after the year you turn 55. 401k only | [IRS](https://www.irs.gov/retirement-plans/plan-participant-employee/retirement-topics-exceptions-to-tax-on-early-distributions) | In `Withdrawals` |
| Substantially equal periodic payments avoid the penalty | Same page | Not built |
| Each Roth conversion has a 5-year wait; the penalty applies only to the taxed part | [IRS Pub. 590-B](https://www.irs.gov/publications/p590b) | In `Withdrawals` |
| Required distributions from age 73; Uniform Lifetime Table; none for a Roth IRA or Roth 401k | [IRS Pub. 590-B](https://www.irs.gov/publications/p590b) | In `Withdrawals` |
| Required distributions start at 75 if born 1960 or later | Confirm | In `Withdrawals` |
| Social Security: earliest 62, full 67 if born 1960 or later, grows until 70 | Confirm | The yearly amount is typed, so not calculated |
