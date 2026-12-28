using PerFi.Blazor.Contracts;
using PerFi.Blazor.Format;

namespace PerFi.Blazor.Pages.Savings;

// The plan editor's values and how they map onto the eight stored fields.
public sealed class PlanForm
{
    public int AccountId { get; set; }
    public ContributionContributorType Contributor { get; set; }
    public DateOnly EffectiveDate { get; set; }

    // Simple view: one amount and one yearly increase.
    public string Amount { get; set; } = string.Empty;
    public string Unit { get; set; } = "$";
    public string Every { get; set; } = "paycheck";
    public string Increase { get; set; } = string.Empty;
    public string IncreaseUnit { get; set; } = "%";

    // Advanced view: every stored field.
    public bool Advanced { get; set; }
    public string[] Fields { get; } = Enumerable.Repeat(string.Empty, 8).ToArray();

    public static readonly IReadOnlyList<string> FieldLabels =
    [
        "$ each paycheck", "$ each paycheck, yearly increase",
        "$ once a year", "$ once a year, yearly increase",
        "% each paycheck", "% each paycheck, yearly increase %",
        "% once a year", "% once a year, yearly increase %"
    ];

    // Field order: $/paycheck, its increase, $/year, its increase, %/paycheck, its increase, %/year, its increase.
    private static int AmountIndex(string unit, string every) => (unit == "%" ? 4 : 0) + (every == "year" ? 2 : 0);

    private static int IncreaseIndex(string increaseUnit, string every) => (increaseUnit == "%" ? 5 : 1) + (every == "year" ? 2 : 0);

    public static PlanForm From(AccountContributionPlanResponse? row, int accountId, ContributionContributorType contributor, DateOnly effective)
    {
        var form = new PlanForm { AccountId = accountId, Contributor = contributor, EffectiveDate = effective };
        if (row is null)
            return form;

        decimal[] values =
        [
            row.DollarAmountPerPayCycle, row.DollarAmountPerPayCycleAnnualIncrease,
            row.DollarAmountAnnual, row.DollarAmountAnnualIncrease,
            row.PercentagePerPayCycle, row.PercentagePerPayCycleAnnualIncrease,
            row.PercentageAnnual, row.PercentageAnnualIncrease
        ];

        for (var i = 0; i < values.Length; i++)
            form.Fields[i] = values[i] == 0 ? string.Empty : Fmt.Number(values[i]);

        var amounts = new[] { 0, 2, 4, 6 }.Where(i => values[i] != 0).ToList();
        var increases = new[] { 1, 3, 5, 7 }.Where(i => values[i] != 0).ToList();

        if (amounts.Count > 0)
        {
            form.Unit = amounts[0] >= 4 ? "%" : "$";
            form.Every = amounts[0] is 2 or 6 ? "year" : "paycheck";
            form.Amount = form.Fields[amounts[0]];
        }

        if (increases.Count > 0)
        {
            form.IncreaseUnit = increases[0] is 5 or 7 ? "%" : "$";
            form.Increase = form.Fields[increases[0]];
        }

        // Anything the simple view cannot hold opens the advanced one, so saving never drops a value.
        form.Advanced = amounts.Count > 1 || increases.Count > 1
            || increases.Count == 1 && increases[0] != IncreaseIndex(form.IncreaseUnit, form.Every);

        return form;
    }

    public void OpenAdvanced()
    {
        Array.Fill(Fields, string.Empty);
        Fields[AmountIndex(Unit, Every)] = Amount;
        Fields[IncreaseIndex(IncreaseUnit, Every)] = Increase;
        Advanced = true;
    }

    // Null when something typed cannot be read or is negative.
    public CreateAccountContributionPlanRequest? ToRequest()
    {
        var texts = Fields.ToArray();
        if (!Advanced)
        {
            Array.Fill(texts, string.Empty);
            texts[AmountIndex(Unit, Every)] = Amount;
            texts[IncreaseIndex(IncreaseUnit, Every)] = Increase;
        }

        var values = new decimal[8];
        for (var i = 0; i < texts.Length; i++)
        {
            if (string.IsNullOrWhiteSpace(texts[i]))
                continue;
            if (!Fmt.TryReadAmount(texts[i].Replace("%", string.Empty), out values[i]) || values[i] < 0)
                return null;
        }

        return Request(values);
    }

    public CreateAccountContributionPlanRequest Stopped() => Request(new decimal[8]);

    private CreateAccountContributionPlanRequest Request(decimal[] values)
        => new(Contributor, EffectiveDate, values[0], values[1], values[2], values[3], values[4], values[5], values[6], values[7]);
}
