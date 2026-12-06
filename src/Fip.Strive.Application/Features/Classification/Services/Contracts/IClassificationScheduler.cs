namespace Fip.Strive.Application.Features.Classification.Services.Contracts;

/// <summary>
/// Puts classification work on the job queue. Nothing here classifies anything — it decides which
/// entries need to be looked at and hands them to step 2's engine.
/// </summary>
public interface IClassificationScheduler
{
    /// <summary>
    /// Queues every catalog entry that has no classification row yet. Called after an import
    /// commits and from the coverage page, and cheap to call when there is nothing to do.
    /// </summary>
    Task<int> QueueUnclassifiedAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Queues the entries one package introduced that nothing has classified yet. What an import
    /// calls on its way out: precise, so a package of mostly-duplicate content does not reclassify
    /// what the catalog already decided about those bytes.
    /// </summary>
    Task<int> QueueForPackageAsync(Guid packageId, CancellationToken cancellationToken = default);

    /// <summary>Queues every catalog entry, classified or not. The coverage page's full re-run.</summary>
    Task<int> QueueAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// The invalidation sweep. Marks stale the classification units whose stored answer was
    /// produced by a classifier that has since changed, plus every entry nothing recognises —
    /// because a changed or newly added classifier may now claim one of those.
    /// </summary>
    /// <remarks>
    /// An entry confidently matched by some <em>other</em> classifier is deliberately left alone,
    /// which is what the roadmap means by re-queueing only the bumped classifier's work. The gap
    /// is that such an entry could newly become ambiguous; the coverage page's full re-run is the
    /// answer to that, and it is cheap enough to be a reasonable one.
    /// </remarks>
    Task<int> SweepStaleAsync(CancellationToken cancellationToken = default);
}
