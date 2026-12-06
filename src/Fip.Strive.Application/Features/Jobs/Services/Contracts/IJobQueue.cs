using Fip.Strive.Application.Features.Jobs.Models;

namespace Fip.Strive.Application.Features.Jobs.Services.Contracts;

public interface IJobQueue
{
    /// <summary>
    /// Upserts the work unit to <c>Pending</c> and wakes the pump. Enqueueing a unit that already
    /// exists resets it rather than adding a row — unless it is running, which is left alone.
    /// </summary>
    /// <param name="payload">
    /// Serialized to JSON. Omit it to keep whatever is already stored — which is what a retry from
    /// the UI does, having no payload of its own to supply.
    /// </param>
    /// <returns>
    /// The unit's id and what happened to it. The outcome is worth reading: it is the only thing
    /// that tells a caller whether the payload it brought was actually taken.
    /// </returns>
    Task<EnqueueResult> EnqueueAsync(
        string kind,
        string targetKey,
        object? payload = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Upserts many payload-less units of one kind in batched statements, following the same rules
    /// as <see cref="EnqueueAsync"/>: a known unit is reset to <c>Pending</c>, a running one is
    /// left alone.
    /// </summary>
    /// <remarks>
    /// Step 3 queues a unit per catalog entry, so the read-then-write that
    /// <see cref="EnqueueAsync"/> does per call is the wrong shape here — a package of a hundred
    /// thousand files would be a hundred thousand round-trips. This is one statement per batch.
    /// It is deliberately payload-less: the target key is the catalog hash and everything else a
    /// handler needs is read from the catalog, so there is nothing per-unit to carry.
    /// </remarks>
    /// <returns>How many units were inserted or reset.</returns>
    Task<int> EnqueueManyAsync(
        string kind,
        IReadOnlyCollection<string> targetKeys,
        CancellationToken cancellationToken = default
    );
}
