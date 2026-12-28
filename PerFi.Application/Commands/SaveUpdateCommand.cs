namespace PerFi.Application.Commands;

// Everything entered on Update. SaveId is new for each filled-in form, so a resend is recognised.
public sealed record SaveUpdateCommand(
    Guid SaveId,
    DateOnly Date,
    IReadOnlyDictionary<int, decimal> AccountIdToBalanceMap,
    IReadOnlyList<SavePaycheckCommand>? Paychecks = null,
    IReadOnlyList<CreateContributionCommand>? Contributions = null);
