namespace PerFi.Domain.Entities;

// Saved What if inputs. A null value uses the plan, budget or saved assumption.
public sealed record RetirementScenario(
    int Id,
    string Name,
    int? RetireAge = null,
    int? StopAge = null,
    decimal? MonthlyAmount = null,
    decimal? Spending = null,
    decimal? StockReturn = null,
    decimal? BondReturn = null);
