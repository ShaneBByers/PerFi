using PerFi.Application.Services.Insights;
using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;

namespace PerFi.Application.Services.Retirement;

// Withdrawal choices being tried. Null keeps the saved one.
public sealed record WithdrawalChoices(
    WithdrawalOrder? Order = null,
    decimal? Bracket = null,
    RothConversionMode? Conversion = null,
    decimal? ConversionAmount = null)
{
    internal RetirementAssumptions ApplyTo(RetirementAssumptions saved) => saved with
    {
        WithdrawalOrder = Order ?? saved.WithdrawalOrder,
        BracketToFillPercentage = Bracket ?? saved.BracketToFillPercentage,
        RothConversionMode = Conversion ?? saved.RothConversionMode,
        RothConversionAmount = ConversionAmount ?? saved.RothConversionAmount
    };
}

internal static class WithdrawalCalculator
{
    public static WithdrawalPlan Compare(FinanceData data, RetirementAssumptions assumptions)
    {
        if (data.Configuration is not { } configuration)
            return new WithdrawalPlan(assumptions, 0, new PotBalances(0, 0, 0, 0, 0), [], []);

        var model = new RetirementModel(data, configuration);
        var retireAge = configuration.RetirementAge;
        var results = Enum.GetValues<WithdrawalOrder>().ToDictionary(order => order, order => RetirementEngine.Run(
            model.Plan(assumptions with { WithdrawalOrder = order }, retireAge, retireAge)));
        var chosen = results[assumptions.WithdrawalOrder];
        var pots = chosen.AtRetirement;

        return new WithdrawalPlan(
            assumptions,
            retireAge,
            new PotBalances(
                Money(pots.Current401k + pots.PreTax), Money(pots.Roth), Money(pots.Hsa), Money(pots.Taxable), Money(pots.Total)),
            [.. results.Select(r => new OrderResult(
                r.Key,
                Money(r.Value.Years.Sum(y => y.Tax)),
                Money(r.Value.Years.Sum(y => y.Penalty)),
                Money(r.Value.Years[^1].Balance),
                r.Value.Years.Count(y => y.UnderBudget)))],
            [.. chosen.Years.Where(y => y.Age >= retireAge).Select(y => new WithdrawalYear(
                y.Age, y.Start.Year, Money(y.Flows.PreTax), Money(y.Flows.Taxable), Money(y.Flows.Roth), Money(y.Flows.Hsa),
                Money(y.Flows.Converted), Money(y.Tax), Money(y.Penalty), Money(y.Short), Money(y.Balance)))]);
    }

    private static decimal Money(double value) => RetirementCalculator.Money(value);
}
