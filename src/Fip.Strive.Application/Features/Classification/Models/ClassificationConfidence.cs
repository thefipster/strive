namespace Fip.Strive.Application.Features.Classification.Models;

/// <summary>
/// What the whole classifier set made of one catalog entry. Derived from the number of matches
/// rather than declared by a classifier: the prototype's classifiers answer yes or no, and the
/// useful uncertainty is between them, not inside one of them.
/// </summary>
public enum ClassificationConfidence
{
    /// <summary>Nothing claimed it. First-class: these stay in the unknown queue, permanently
    /// visible, which is where a deferred format waits for a classifier to be written.</summary>
    Unknown,

    /// <summary>Exactly one classifier claimed it. The only state step 4 will extract from.</summary>
    Confident,

    /// <summary>More than one claimed it. A classifier bug or a genuinely overlapping format;
    /// either way a person has to look, so it is surfaced rather than resolved by a tie-break.</summary>
    Ambiguous,
}
