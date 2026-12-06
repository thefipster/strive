using Fip.Strive.Application.Features.Classification.Models;

namespace Fip.Strive.Application.Features.Classification.Services.Contracts;

/// <summary>
/// One detector. Looks at the cheap signals on a <see cref="FileProbe"/> — path, extension, header
/// line, leading JSON properties, XML tags — and either claims the file or says why not. Never
/// parses it: that is step 4's job, and keeping the two apart is what lets classification run over
/// the whole catalog for the price of one short read per entry.
/// </summary>
/// <remarks>
/// Implementations are discovered from DI. They must be pure functions of the probe: the engine
/// runs them in any order and caches nothing, and a classifier that depended on state outside the
/// probe would make a re-run disagree with the run it is meant to reproduce.
/// </remarks>
public interface IFileClassifier
{
    /// <summary>
    /// Stable identity, used as the <c>classifierId</c> half of a stored result's provenance.
    /// Defaults to the implementation type's name, which is stable as long as the class is not
    /// renamed — and renaming it is exactly the case where provenance should notice.
    /// </summary>
    string ClassifierId => GetType().Name;

    /// <summary>What this classifier recognises.</summary>
    DataSource Source { get; }

    /// <summary>
    /// Bumped whenever the classifier's answer could change. The invalidation sweep re-queues the
    /// entries this classifier matched at an older version, and every entry nothing recognises,
    /// since a changed classifier may now claim one of those.
    /// </summary>
    int Version { get; }

    ClassifierVerdict Classify(FileProbe probe);
}
