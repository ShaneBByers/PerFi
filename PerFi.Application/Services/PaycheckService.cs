using PerFi.Application.Commands;
using PerFi.Application.Interfaces;
using PerFi.Domain.Entities;
using PerFi.Domain.Interfaces;
using PerFi.Domain.Results;

namespace PerFi.Application.Services;

internal class PaycheckService(IPaycheckRepository paychecks) : IPaycheckService
{
    public Task<IReadOnlyList<Paycheck>> GetPaychecksAsync(CancellationToken cancellationToken = default)
        => paychecks.GetPaychecksAsync(cancellationToken);

    public async Task<Result<int>> CreateAsync(SavePaycheckCommand command, CancellationToken cancellationToken = default)
    {
        if (Check(command) is { } error)
            return Result<int>.Failure(error);

        try
        {
            return await paychecks.AddPaycheckAsync(ToPaycheck(0, command), Contributions(command) ?? [], cancellationToken);
        }
        catch (ArgumentException ex)
        {
            return Result<int>.Failure(ex.Message);
        }
    }

    public async Task<Result> UpdateAsync(int id, SavePaycheckCommand command, CancellationToken cancellationToken = default)
    {
        if (Check(command) is { } error)
            return Result.Failure(error);

        try
        {
            return await paychecks.UpdatePaycheckAsync(
                ToPaycheck(id, command), Contributions(command), command.UnlinkedContributionIds, cancellationToken);
        }
        catch (ArgumentException ex)
        {
            return Result.Failure(ex.Message);
        }
    }

    public Task<Result> DeleteAsync(int id, CancellationToken cancellationToken = default)
        => paychecks.DeletePaycheckAsync(id, cancellationToken);

    private static string? Check(SavePaycheckCommand command)
    {
        if (command.PayDate == default)
            return "Pay date is required.";
        if (!Enum.IsDefined(command.Type))
            return "Paycheck type is not valid.";
        if (command.GrossAmount <= 0)
            return "Gross pay must be above 0.";
        if (command.Deductions.Any(d => !Enum.IsDefined(d.Type)))
            return "Deduction type is not valid.";
        if (command.Deductions.Any(d => d.Amount < 0))
            return "Deductions cannot be negative.";
        if (command.Deductions.Select(d => d.Type).Distinct().Count() != command.Deductions.Count)
            return "Each deduction can appear only once.";

        return null;
    }

    private static Paycheck ToPaycheck(int id, SavePaycheckCommand command)
        => new(id, command.PayDate, command.Type, command.GrossAmount, [.. command.Deductions.Where(d => d.Amount > 0)]);

    private static IReadOnlyList<Contribution>? Contributions(SavePaycheckCommand command)
        => command.Contributions?
            .Select(c => new Contribution(c.Date ?? command.PayDate, c.Amount, c.Contributor, c.AccountId) { Id = c.Id ?? 0 })
            .ToList();
}
