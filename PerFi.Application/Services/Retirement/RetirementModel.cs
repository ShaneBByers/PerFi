using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities;

namespace PerFi.Application.Services.Retirement;

// The recorded data as engine inputs. Counts invested accounts only.
internal sealed class RetirementModel
{
    private readonly FinanceData _data;
    private readonly UserConfiguration _configuration;
    private readonly HashSet<int> _current401k;
    private readonly List<(LedgerAccount Account, IReadOnlyList<AccountContributionPlan> Rows, bool Own)> _plans;
    private readonly Dictionary<(DateOnly, DateOnly), IReadOnlyList<(LedgerAccount Account, bool Own, double Amount)>> _paid = [];

    public RetirementModel(FinanceData data, UserConfiguration configuration)
    {
        _data = data;
        _configuration = configuration;
        Ledger = new Ledger(data);

        var invested = Ledger.Accounts.Where(a => a.IsInvested).ToDictionary(a => a.Id);
        _current401k =
        [
            .. invested.Values
                .Where(a => a.Kind == AccountKind.Plan401k && !a.IsClosedOn(data.Today) && data.Plans.Any(p => p.AccountId == a.Id))
                .Select(a => a.Id)
        ];
        _plans =
        [
            .. data.Plans
                .Where(p => invested.ContainsKey(p.AccountId))
                .GroupBy(p => (p.AccountId, p.ContributorType))
                .Select(g => (invested[g.Key.AccountId], (IReadOnlyList<AccountContributionPlan>)[.. g],
                    g.Key.ContributorType == ContributionContributorType.Self))
        ];

        Balances = new Pots();
        foreach (var account in invested.Values)
            Balances.Add(Deposit(account, false, Math.Max(0, (double)Ledger.Balance(Ledger.Last, account.Id))));
        // Deposits count as basis; the estimate replaces that.
        Balances.RothContributions = (double)BasisCalculator.Estimate(data, Ledger, TaxTreatment.Roth);
        Balances.TaxableBasis = (double)BasisCalculator.Estimate(data, Ledger, TaxTreatment.Taxable);

        Budget = BudgetCalculator.SpendingByAge(data);
    }

    public Ledger Ledger { get; }
    public Pots Balances { get; }
    public Func<int, decimal> Budget { get; }

    public EnginePlan Plan(
        RetirementAssumptions assumptions, int retireAge, int stopAge,
        decimal? monthly = null, decimal? spending = null)
    {
        Func<int, decimal> byAge = spending is { } custom ? _ => custom : Budget;

        return new EnginePlan(
            _data.Today,
            _configuration.BirthDate,
            retireAge,
            assumptions.PlanToAge,
            Math.Min(stopAge, retireAge),
            _data.AllocationSteps,
            assumptions,
            Balances,
            monthly is { } amount ? Fixed((double)amount) : Planned,
            age => (double)byAge(age));
    }

    // Your own planned contributions over the year from today.
    public decimal PlannedOwn
        => RetirementCalculator.Money(Paid(_data.Today, _data.Today.AddYears(1)).Where(p => p.Own).Sum(p => p.Amount));

    // What you put in each year to get the whole employer match, on today's pay.
    public decimal? MatchAmount
        => _data.Assumptions.FullMatchPercentage is { } match
            ? Math.Round(SalaryInTodaysDollars(RetirementEngine.AgeOn(_configuration.BirthDate, _data.Today)) * match / 100, 2)
            : null;

    // Contributions with your own replaced, from an age, by a yearly total. Your 401k gets at least
    // the full match; the rest is split as your plan splits it. Employer money stays as planned.
    public Func<DateOnly, DateOnly, Additions> OwnAmount(int fromAge, double yearly) => (after, through) =>
    {
        if (RetirementEngine.AgeOn(_configuration.BirthDate, after) < fromAge)
            return Planned(after, through);

        var years = (through.DayNumber - after.DayNumber) / 365.25;
        var paid = Paid(after, through);
        var total = paid.Where(p => !p.Own).Aggregate(default(Additions), (sum, p) => sum + Deposit(p.Account, false, p.Amount));
        var own = paid.Where(p => p.Own).ToList();
        var match = (double)(_data.Assumptions.FullMatchPercentage ?? 0) / 100;
        var floor = match * (double)SalaryInTodaysDollars(RetirementEngine.AgeOn(_configuration.BirthDate, after)) * years;
        var amount = Math.Max(yearly * years, floor);

        var planned401k = own.Where(p => Is401k(p.Account)).Sum(p => p.Amount);
        var plannedOther = own.Where(p => !Is401k(p.Account)).Sum(p => p.Amount);
        var planned = planned401k + plannedOther;
        var to401k = planned > 0 ? Math.Max(floor, amount * planned401k / planned) : amount;

        // With nothing planned for a kind, its share goes to your 401k or, without one, to pre-tax.
        if (planned401k <= 0 && to401k > 0)
        {
            var fallback = Ledger.Accounts.FirstOrDefault(a => _current401k.Contains(a.Id));
            total += fallback is null ? new Additions(0, to401k, 0, 0, 0, 0) : Deposit(fallback, true, to401k);
        }

        foreach (var p in own)
        {
            var is401k = Is401k(p.Account);
            var pool = is401k ? planned401k : plannedOther;
            var share = is401k ? to401k : amount - to401k;
            if (pool > 0)
                total += Deposit(p.Account, true, share * p.Amount / pool);
        }

        if (plannedOther <= 0 && planned401k > 0 && amount > to401k)
            total += new Additions(0, amount - to401k, 0, 0, 0, 0);

        return total;
    };

    private static bool Is401k(LedgerAccount account) => account.Kind == AccountKind.Plan401k;

    private Additions Planned(DateOnly after, DateOnly through)
        => Paid(after, through).Aggregate(default(Additions), (total, p) => total + Deposit(p.Account, p.Own, p.Amount));

    // A custom monthly amount, split the way the plan splits it.
    private Func<DateOnly, DateOnly, Additions> Fixed(double monthly) => (after, through) =>
    {
        var amount = monthly * 12 * (through.DayNumber - after.DayNumber) / 365.25;
        var shares = Planned(after, through);
        if (shares.Total <= 0)
        {
            shares = new Additions(Balances.Current401k, Balances.PreTax, Balances.Roth, Balances.Roth, Balances.Hsa, Balances.Taxable);
        }

        return shares.Total > 0 ? shares.Scale(amount / shares.Total) : new Additions(0, amount, 0, 0, 0, 0);
    };

    // Plan amounts on each payday after the first date and on or before the second, in today's dollars.
    private IReadOnlyList<(LedgerAccount Account, bool Own, double Amount)> Paid(DateOnly after, DateOnly through)
    {
        if (_paid.TryGetValue((after, through), out var cached))
            return cached;

        var paid = new List<(LedgerAccount, bool, double)>();
        if (_plans.Count > 0)
        {
            var inflation = 1 + (double)_configuration.ExpectedAnnualInflationPercentage / 100;
            foreach (var payDate in PaySchedule.PayDates(_configuration, after.AddDays(1), through))
            {
                var deflator = Math.Pow(inflation, (payDate.DayNumber - _data.Today.DayNumber) / 365.25);

                foreach (var (account, rows, own) in _plans)
                {
                    if (!account.IsClosedOn(payDate))
                        paid.Add((account, own, (double)PaySchedule.PlanAmount(rows, _data.Salaries, _configuration, payDate) / deflator));
                }
            }
        }

        _paid[(after, through)] = paid;
        return paid;
    }

    private Additions Deposit(LedgerAccount account, bool own, double amount) => account.TaxTreatment switch
    {
        TaxTreatment.Roth => new Additions(0, 0, amount, own ? amount : 0, 0, 0),
        TaxTreatment.HSA => new Additions(0, 0, 0, 0, amount, 0),
        TaxTreatment.Taxable => new Additions(0, 0, 0, 0, 0, amount),
        _ => _current401k.Contains(account.Id)
            ? new Additions(amount, 0, 0, 0, 0, 0)
            : new Additions(0, amount, 0, 0, 0, 0)
    };

    // Open invested accounts with no tax treatment are counted as pre-tax and flagged.
    public IReadOnlyList<string> Untaxed
        => [.. Ledger.Accounts
            .Where(a => a.IsInvested && a.TaxTreatment is null && !a.IsClosedOn(_data.Today))
            .Select(a => a.Name)];

    public decimal SalaryInTodaysDollars(int age)
    {
        if (_data.Salaries.Count == 0)
            return 0;

        var date = _configuration.BirthDate.AddYears(age);
        var salary = PaySchedule.SalaryAt(_data.Salaries, _configuration, date);
        var years = Math.Max(0, date.DayNumber - _data.Today.DayNumber) / 365.25;
        var inflation = Math.Pow(1 + (double)_configuration.ExpectedAnnualInflationPercentage / 100, years);

        return salary / (decimal)inflation;
    }
}
