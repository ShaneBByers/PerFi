using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities;

namespace PerFi.Tests.Application.Unit.Insights;

// Builds small synthetic data sets. Account ids are used as keys everywhere.
internal sealed class Sample
{
    private readonly List<Account> _accounts = [];
    private readonly List<(DateOnly Date, (int Account, decimal Balance)[] Balances)> _entries = [];
    private readonly List<Contribution> _contributions = [];
    private readonly List<AccountContributionPlan> _plans = [];
    private readonly List<SalaryProgression> _salaries = [];
    private readonly List<Transaction> _transactions = [];
    private readonly List<TransactionCategory> _categories = [];
    private readonly List<Paycheck> _paychecks = [];

    public DateOnly Today { get; set; } = new(2026, 12, 27);
    public UserConfiguration? Configuration { get; set; } =
        new(new DateOnly(1996, 5, 14), PayCycleType.BiWeekly, new DateOnly(2026, 1, 9), 3m, 3m, 55);

    public static DateOnly Day(string text) => DateOnly.ParseExact(text, "yyyy-MM-dd");

    public Sample Account(int id, AccountKind kind, string? name = null, string? closed = null, TaxTreatment? tax = null, decimal? stocks = null)
    {
        _accounts.Add(new Account(id, name ?? $"{kind} {id}", kind)
        {
            ClosedDate = closed is null ? null : Day(closed), TaxTreatment = tax, StockPercentage = stocks
        });
        return this;
    }

    public Sample Entry(string date, params (int Account, decimal Balance)[] balances)
    {
        _entries.Add((Day(date), balances));
        return this;
    }

    public Sample Contribution(string date, int account, decimal amount, ContributionContributorType contributor = ContributionContributorType.Self)
    {
        _contributions.Add(new Contribution(_contributions.Count + 1, Day(date), amount, contributor, account));
        return this;
    }

    public Sample Plan(int account, string effective, decimal perPayCycle = 0, decimal percent = 0, decimal annual = 0,
        decimal increase = 0, ContributionContributorType contributor = ContributionContributorType.Self)
    {
        _plans.Add(new AccountContributionPlan(_plans.Count + 1, account, contributor, Day(effective),
            perPayCycle, 0, annual, 0, percent, increase, 0, 0));
        return this;
    }

    public Sample Salary(string effective, decimal annual)
    {
        _salaries.Add(new SalaryProgression(_salaries.Count + 1, Day(effective), annual));
        return this;
    }

    public Sample Spend(string date, string category, decimal amount, string group = "Daily")
    {
        var match = _categories.FirstOrDefault(c => c.Name == category);
        if (match is null)
        {
            match = new TransactionCategory(_categories.Count + 1, category, new TransactionCategoryGroup(group == "Daily" ? 1 : 2, group));
            _categories.Add(match);
        }

        _transactions.Add(new Transaction(_transactions.Count + 1, Day(date), "Shop", amount, match, 1));
        return this;
    }

    public Sample Paycheck(string date, decimal gross, PaycheckType type = PaycheckType.Regular, decimal tax = 0,
        params (int Account, decimal Amount)[] payroll)
    {
        var id = _paychecks.Count + 1;
        _paychecks.Add(new Paycheck(id, Day(date), type, gross,
            tax > 0 ? [new PaycheckDeduction(DeductionType.FederalTax, tax)] : []));

        foreach (var (account, amount) in payroll)
        {
            _contributions.Add(new Contribution(_contributions.Count + 1, Day(date), amount, ContributionContributorType.Self, account)
            {
                PaycheckId = id
            });
        }

        return this;
    }

    public FinanceData Build()
    {
        var accounts = _accounts.ToDictionary(account => account.Id);
        var snapshots = _entries
            .Select((entry, index) => new FinanceSnapshot(index + 1, entry.Date,
                [.. entry.Balances.Select(b => new AccountBalance(accounts[b.Account], b.Balance))]))
            .ToList();

        return new FinanceData(Today, _accounts, [], snapshots, _contributions, _plans, _salaries, Configuration,
            _transactions, _categories, [.. _categories.Select(c => c.Group).DistinctBy(g => g.Id)])
        {
            Paychecks = _paychecks
        };
    }
}
