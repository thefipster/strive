using Fip.Strive.Application.Features.Jobs.Models;

namespace Fip.Strive.Application.Features.Jobs.Services.Contracts;

public interface IJobReader
{
    /// <param name="kind">Null for the whole table.</param>
    Task<JobCounts> GetCountsAsync(
        string? kind = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>Unfinished work first, then the most recent finished work.</summary>
    /// <param name="kind">
    /// Null for the whole table. Worth filtering once a second kind exists: classification queues
    /// a unit per catalog entry, and an unpack row would otherwise never be visible again.
    /// </param>
    Task<IReadOnlyList<JobRow>> GetJobsAsync(
        int take = 100,
        string? kind = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// The kinds that actually have rows, so the UI's filter offers what exists rather than what
    /// is registered — a kind nobody has queued yet is not a useful thing to filter by.
    /// </summary>
    Task<IReadOnlyList<string>> GetKindsAsync(CancellationToken cancellationToken = default);
}
