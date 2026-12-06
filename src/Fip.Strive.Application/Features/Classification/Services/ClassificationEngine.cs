using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services.Contracts;
using Microsoft.Extensions.Logging;

namespace Fip.Strive.Application.Features.Classification.Services;

/// <summary>
/// Runs every classifier over one probe and reports all of their verdicts. Deliberately does not
/// stop at the first match: knowing that two classifiers claim a file is the whole value of the
/// ambiguous state, and a short-circuit would hide exactly the bug that state exists to surface.
/// </summary>
public sealed class ClassificationEngine(
    IEnumerable<IFileClassifier> classifiers,
    IClassifierRegistry registry,
    ILogger<ClassificationEngine> logger
) : IClassificationEngine
{
    private readonly IFileClassifier[] _classifiers = classifiers.ToArray();

    public ClassificationReport Classify(FileProbe probe)
    {
        var outcomes = new List<ClassifierOutcome>(_classifiers.Length);

        foreach (var classifier in _classifiers)
        {
            var descriptor = new ClassifierDescriptor(
                classifier.ClassifierId,
                classifier.Source,
                classifier.Version
            );

            outcomes.Add(new ClassifierOutcome(descriptor, Run(classifier, probe)));
        }

        return new ClassificationReport(probe.Hash, registry.Fingerprint, outcomes);
    }

    /// <summary>
    /// A classifier that throws is a bug in that classifier, not a verdict about the file. It is
    /// contained so one broken classifier cannot stop the other sixty from deciding, and recorded
    /// as a rejection carrying the exception message — which puts it in front of whoever opens the
    /// entry's diagnosis instead of only in the log.
    /// </summary>
    private ClassifierVerdict Run(IFileClassifier classifier, FileProbe probe)
    {
        try
        {
            return classifier.Classify(probe);
        }
        catch (Exception exception)
        {
            logger.LogError(
                exception,
                "Classifier {ClassifierId} threw on entry {Hash}; treating it as a non-match",
                classifier.ClassifierId,
                probe.Hash
            );

            return ClassifierVerdict.Reject($"The classifier failed: {exception.Message}");
        }
    }
}
