using Fip.Strive.Application.Features.Jobs.Models;
using Fip.Strive.Application.Features.Jobs.Services.Contracts;
using Fip.Strive.Application.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Fip.Strive.Application.Features.Jobs.Services;

public sealed class JobReader(StriveContext context) : IJobReader
{
    public async Task<JobCounts> GetCountsAsync(
        string? kind = null,
        CancellationToken cancellationToken = default
    )
    {
        // One round trip rather than five: every open jobs page re-reads this on every change.
        var counts = await Filtered(kind)
            .GroupBy(job => job.State)
            .Select(group => new { State = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.State, row => row.Count, cancellationToken);

        return new JobCounts(
            counts.GetValueOrDefault(JobState.Pending),
            counts.GetValueOrDefault(JobState.Running),
            counts.GetValueOrDefault(JobState.Succeeded),
            counts.GetValueOrDefault(JobState.Failed),
            counts.GetValueOrDefault(JobState.Stale)
        );
    }

    public async Task<IReadOnlyList<JobRow>> GetJobsAsync(
        int take = 100,
        string? kind = null,
        CancellationToken cancellationToken = default
    ) =>
        await Filtered(kind)
            // Running, then everything waiting, then everything finished — someone opening this
            // page is looking for what is happening now, not for last week's successes. Stale sits
            // with Pending because it means the same thing: this unit is waiting to be redone.
            .OrderBy(job =>
                job.State == JobState.Running ? 0
                : job.State == JobState.Pending || job.State == JobState.Stale ? 1
                : 2
            )
            .ThenByDescending(job => job.FinishedUtc ?? job.StartedUtc ?? job.EnqueuedUtc)
            .Take(take)
            .Select(job => new JobRow(
                job.Id,
                job.Kind,
                job.TargetKey,
                job.ComponentId,
                job.ComponentVersion,
                job.State,
                job.Attempts,
                job.Error,
                job.ProgressCurrent,
                job.ProgressTotal,
                job.ProgressNote,
                job.EnqueuedUtc,
                job.StartedUtc,
                job.FinishedUtc
            ))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<string>> GetKindsAsync(
        CancellationToken cancellationToken = default
    ) =>
        await context
            .Jobs.AsNoTracking()
            .Select(job => job.Kind)
            .Distinct()
            .OrderBy(kind => kind)
            .ToListAsync(cancellationToken);

    private IQueryable<Job> Filtered(string? kind)
    {
        var query = context.Jobs.AsNoTracking();

        return string.IsNullOrEmpty(kind) ? query : query.Where(job => job.Kind == kind);
    }
}
