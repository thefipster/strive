using Fip.Strive.Application.Features.Classification.Services.Contracts;
using Fip.Strive.Application.Features.Jobs.Models;
using Fip.Strive.Application.Features.Jobs.Services.Contracts;
using Microsoft.Extensions.Logging;

namespace Fip.Strive.Application.Features.Classification.Services;

/// <summary>
/// Classification, as a job: one work unit per catalog entry, keyed by the entry's content hash.
/// </summary>
/// <remarks>
/// <para>
/// Idempotent, which startup recovery requires: the unit reads a blob that never changes and
/// replaces the entry's classification outright, so running it twice leaves exactly what running
/// it once does.
/// </para>
/// <para>
/// <see cref="Version"/> is the <em>engine's</em> version, not the classifier set's. Per-classifier
/// versions live on the rows this writes, where they can invalidate one classifier's work without
/// invalidating everything — a single integer on the handler could only ever say "all of it".
/// Bump this one if the shape of what gets stored changes.
/// </para>
/// </remarks>
public sealed class ClassifyJobHandler(
    IProbeFactory probes,
    IClassificationEngine engine,
    IClassificationWriter writer,
    ILogger<ClassifyJobHandler> logger
) : IJobHandler, IJobComponentSource
{
    public const string JobKind = "classify";

    public static JobComponent Component { get; } = new(JobKind, JobKind, Version: 1);

    public string Kind => Component.Kind;

    public string ComponentId => Component.ComponentId;

    public int Version => Component.Version;

    public async Task ExecuteAsync(JobContext context, CancellationToken cancellationToken)
    {
        var hash = context.Job.TargetKey;

        var probe = await probes.CreateAsync(hash, cancellationToken)
            // A catalogued hash with no bytes behind it is a storage fault, not an unclassifiable
            // file. Failing the unit puts it on the jobs page with a readable error instead of
            // quietly filing the entry as unknown, which is where it would never be looked at
            // again.
            ?? throw new InvalidOperationException(
                $"Catalog entry {hash} has no blob in the store."
            );

        var report = engine.Classify(probe);

        await writer.SaveAsync(report, cancellationToken);

        context.Progress.Report(new JobProgress(1, 1, probe.Path));

        logger.LogDebug(
            "Classified {Hash} as {Confidence} ({Source})",
            hash,
            report.Confidence,
            report.Winner?.Classifier.Source
        );
    }
}
