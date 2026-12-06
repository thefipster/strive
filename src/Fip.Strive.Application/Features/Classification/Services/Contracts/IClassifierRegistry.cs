using Fip.Strive.Application.Features.Classification.Models;

namespace Fip.Strive.Application.Features.Classification.Services.Contracts;

/// <summary>
/// Every registered classifier's identity and version, built once at startup. The version registry
/// the roadmap asks for, and the thing the invalidation sweep compares stored results against.
/// </summary>
public interface IClassifierRegistry
{
    IReadOnlyList<ClassifierDescriptor> All { get; }

    /// <summary>
    /// A hash over every classifier's id and version, ordered. Stamped on each classification so
    /// the sweep can tell an entry decided by the current set from one decided by an older one —
    /// which is how a newly added classifier reaches the entries nothing used to recognise.
    /// </summary>
    string Fingerprint { get; }

    ClassifierDescriptor? Find(string classifierId);

    /// <summary>
    /// Sources no classifier handles. The coverage matrix lists these as gaps; they are the
    /// formats the prototype named but never learned to recognise.
    /// </summary>
    IReadOnlyList<DataSource> UnhandledSources { get; }
}
