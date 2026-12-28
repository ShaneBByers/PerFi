using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Retirement;

// Inputs to a simulation. Null keeps the saved assumption, plan or budget.
// A null stock share follows the allocation plan; null crash and cut leave them out.
public sealed record SimulationRequest(
    int Runs = 1_000,
    int? RetireAge = null,
    int? PlanToAge = null,
    decimal? Spending = null,
    decimal? StockPercentage = null,
    decimal? StockReturn = null,
    decimal? BondReturn = null,
    decimal? StockVolatility = null,
    decimal? BondVolatility = null,
    decimal? CrashPercentage = null,
    decimal? CutPercentage = null,
    decimal? SocialSecurityAmount = null,
    int? SocialSecurityStartAge = null,
    WithdrawalChoices? Choices = null)
{
    internal RetirementAssumptions ApplyTo(RetirementAssumptions saved)
    {
        var assumptions = saved with
        {
            PlanToAge = PlanToAge ?? saved.PlanToAge,
            StockReturnPercentage = StockReturn ?? saved.StockReturnPercentage,
            BondReturnPercentage = BondReturn ?? saved.BondReturnPercentage,
            StockVolatilityPercentage = StockVolatility ?? saved.StockVolatilityPercentage,
            BondVolatilityPercentage = BondVolatility ?? saved.BondVolatilityPercentage,
            SocialSecurityAnnualAmount = SocialSecurityAmount ?? saved.SocialSecurityAnnualAmount,
            SocialSecurityStartAge = SocialSecurityStartAge ?? saved.SocialSecurityStartAge
        };

        return Choices?.ApplyTo(assumptions) ?? assumptions;
    }

    internal string? Check()
    {
        if (Runs is < 100 or > 10_000)
            return "Runs must be from 100 to 10,000.";
        if (RetireAge is < 30 or > 90)
            return "Retire from 30 to 90.";
        if (Spending < 0)
            return "Spending cannot be negative.";
        if (StockPercentage is < 0 or > 100)
            return "Stocks must be from 0% to 100%.";
        return CrashPercentage is < 0 or > 100 || CutPercentage is < 0 or > 100
            ? "Crash and spending cut must be from 0% to 100%."
            : null;
    }
}

internal static class SimulationCalculator
{
    // Fixed, so the same inputs always give the same answer.
    private const int Seed = 20_260_101;

    private static readonly int[] Percentiles = [10, 50, 90];

    public static SimulationResult Run(
        FinanceData data, SimulationRequest request, RetirementAssumptions assumptions,
        CancellationToken cancellationToken = default)
    {
        if (data.Configuration is not { } configuration)
            return new SimulationResult(0, 0, assumptions, 0, 0, 0, 0, [], [], []);

        var model = new RetirementModel(data, configuration);
        var retireAge = request.RetireAge ?? configuration.RetirementAge;
        var basePlan = model.Plan(assumptions, retireAge, retireAge, spending: request.Spending) with
        {
            DownYearCut = (double)(request.CutPercentage ?? 0) / 100
        };
        var periods = RetirementEngine.Periods(basePlan);
        var market = new Market(basePlan, periods, request);

        var orders = Enum.GetValues<WithdrawalOrder>();
        var plans = orders
            .Select(order => basePlan with { Assumptions = assumptions with { WithdrawalOrder = order } })
            .ToArray();
        var chosen = Array.IndexOf(orders, assumptions.WithdrawalOrder);

        var runs = request.Runs;
        var ending = new double[orders.Length][];
        var shortYears = new int[orders.Length][];
        for (var o = 0; o < orders.Length; o++)
        {
            ending[o] = new double[runs];
            shortYears[o] = new int[runs];
        }

        var balances = periods.Select(_ => new double[runs]).ToArray();

        Parallel.For(0, runs, new ParallelOptions { CancellationToken = cancellationToken }, run =>
        {
            var returns = market.Path(run);
            for (var o = 0; o < plans.Length; o++)
            {
                var years = RetirementEngine.Simulate(plans[o], periods, returns).Years;
                ending[o][run] = years[^1].Balance;
                shortYears[o][run] = years.Count(y => y.UnderBudget);

                if (o != chosen)
                    continue;

                for (var i = 0; i < years.Count; i++)
                    balances[i][run] = years[i].Balance;
            }
        });

        foreach (var column in balances)
            Array.Sort(column);

        // Ordered from the worst run: less money left, then more years short.
        var ranked = Enumerable.Range(0, runs)
            .OrderBy(run => ending[chosen][run])
            .ThenByDescending(run => shortYears[chosen][run])
            .ToArray();

        static int At(int percentile, int count) => (int)Math.Floor(percentile / 100.0 * (count - 1));
        static decimal Money(double value) => RetirementCalculator.Money(value);
        decimal Success(int o) => (decimal)shortYears[o].Count(y => y == 0) / runs * 100;

        return new SimulationResult(
            runs,
            retireAge,
            assumptions,
            Success(chosen),
            Money(ending[chosen][ranked[At(10, runs)]]),
            Money(ending[chosen][ranked[At(50, runs)]]),
            Money(ending[chosen][ranked[At(90, runs)]]),
            [.. periods.Select((p, i) => new PercentilePoint(
                p.Age + 1, Money(balances[i][At(10, runs)]), Money(balances[i][At(50, runs)]), Money(balances[i][At(90, runs)])))],
            [.. orders.Select((order, o) =>
            {
                var sorted = ending[o].Order().ToArray();
                return new SimulationOrder(order, Success(o), Money(sorted[At(50, runs)]));
            })],
            [.. Percentiles.Select(percentile =>
            {
                var returns = market.Path(ranked[At(percentile, runs)]);
                var years = RetirementEngine.Simulate(plans[chosen], periods, returns).Years;
                return new SimulationRun(percentile, [.. years.Select((y, i) => new SimulationYear(
                    y.Age, Math.Round((decimal)returns[i] * 100, 1), Money(y.Withdrawn), Money(y.Tax), Money(y.Short), Money(y.Balance)))]);
            })]);
    }

    // Lognormal yearly returns for stocks and bonds, drawn independently. The typed return is the
    // median year and the volatility is the spread around it.
    private sealed class Market
    {
        private readonly (double Median, double Spread) _stocks;
        private readonly (double Median, double Spread) _bonds;
        private readonly double[] _stockShare;
        private readonly int _crashYear;
        private readonly double _crash;

        public Market(EnginePlan plan, IReadOnlyList<EnginePeriod> periods, SimulationRequest request)
        {
            var rules = plan.Assumptions;
            _stocks = Shape(rules.StockReturnPercentage, rules.StockVolatilityPercentage);
            _bonds = Shape(rules.BondReturnPercentage, rules.BondVolatilityPercentage);
            _stockShare =
            [
                .. periods.Select(p => (double)(request.StockPercentage is { } share
                    ? share / 100
                    : RetirementEngine.StockShare(plan.Allocation, p.Age)))
            ];
            _crashYear = request.CrashPercentage is null
                ? -1
                : periods.TakeWhile(p => p.Age < plan.RetirementAge).Count();
            _crash = -(double)(request.CrashPercentage ?? 0) / 100;
        }

        private static (double, double) Shape(decimal returnPercentage, decimal volatilityPercentage)
        {
            var median = 1 + (double)returnPercentage / 100;
            var ratio = (double)volatilityPercentage / 100 / median;
            // Solves for the log spread that gives this standard deviation around the median.
            var spread = Math.Sqrt(Math.Log((1 + Math.Sqrt(1 + 4 * ratio * ratio)) / 2));
            return (median, spread);
        }

        public double[] Path(int run)
        {
            var random = new Random(Seed + run);
            var returns = new double[_stockShare.Length];

            for (var i = 0; i < returns.Length; i++)
            {
                // Box-Muller: two independent standard normals.
                var radius = Math.Sqrt(-2 * Math.Log(1 - random.NextDouble()));
                var angle = 2 * Math.PI * random.NextDouble();
                var stocks = _stocks.Median * Math.Exp(_stocks.Spread * radius * Math.Cos(angle)) - 1;
                var bonds = _bonds.Median * Math.Exp(_bonds.Spread * radius * Math.Sin(angle)) - 1;
                if (i == _crashYear)
                    stocks = _crash;

                returns[i] = _stockShare[i] * stocks + (1 - _stockShare[i]) * bonds;
            }

            return returns;
        }
    }
}
