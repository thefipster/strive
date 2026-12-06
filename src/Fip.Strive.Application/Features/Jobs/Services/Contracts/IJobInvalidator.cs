namespace Fip.Strive.Application.Features.Jobs.Services.Contracts;

/// <summary>
/// The staleness mechanic step 2 deferred. Marks settled work units <c>Stale</c>, which puts them
/// back in front of the pump without anyone having to enumerate them one at a time.
/// </summary>
public interface IJobInvalidator
{
    /// <summary>
    /// Marks stale every unit of <paramref name="kind"/> whose target key the given query returns.
    /// </summary>
    /// <param name="targetKeys">
    /// A query, not a list. A version bump can invalidate hundreds of thousands of units, and
    /// composing the caller's predicate into one statement is what keeps the sweep a single
    /// round-trip instead of an <c>IN</c> clause the size of the catalog. Must be built from the
    /// same <c>StriveContext</c>.
    /// </param>
    /// <returns>How many units were marked.</returns>
    Task<int> MarkStaleAsync(
        string kind,
        IQueryable<string> targetKeys,
        CancellationToken cancellationToken = default
    );
}
