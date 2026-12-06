using Fip.Strive.Application.Features.Jobs.Models;
using Fip.Strive.Application.Features.Jobs.Services.Contracts;
using Fip.Strive.Application.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Fip.Strive.Application.Features.Jobs.Services;

public sealed class JobInvalidator(
    StriveContext context,
    JobSignal signal,
    ILogger<JobInvalidator> logger
) : IJobInvalidator
{
    public async Task<int> MarkStaleAsync(
        string kind,
        IQueryable<string> targetKeys,
        CancellationToken cancellationToken = default
    )
    {
        // Succeeded and Failed only. A Pending unit is already queued and marking it stale would
        // gain nothing; a Running one belongs to the worker holding it, and a claimed row is never
        // touched from outside the runner — the same rule single-row enqueue follows.
        var affected = await context
            .Jobs.Where(job =>
                job.Kind == kind
                && (job.State == JobState.Succeeded || job.State == JobState.Failed)
                && targetKeys.Contains(job.TargetKey)
            )
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(job => job.State, JobState.Stale),
                cancellationToken
            );

        if (affected == 0)
            return 0;

        // After the statement, like every other enqueue path: the pump must never wake for rows it
        // cannot yet see.
        signal.Set();

        logger.LogInformation("Marked {Count} {Kind} units stale", affected, kind);
        return affected;
    }
}
