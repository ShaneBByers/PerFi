using PerFi.Domain.Results;

namespace PerFi.Domain.Interfaces;

public interface IUnitOfWork
{
    // Runs the action in one transaction, rolled back when the result is a failure.
    // The action may run more than once, so it must read what it needs itself.
    Task<TResult> ExecuteAsync<TResult>(Func<CancellationToken, Task<TResult>> action, CancellationToken cancellationToken = default)
        where TResult : Result;
}
