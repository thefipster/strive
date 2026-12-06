using System.Security.Cryptography;
using System.Text;
using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services.Contracts;

namespace Fip.Strive.Application.Features.Classification.Services;

/// <summary>
/// The version registry. Built once from everything DI knows about, and the only place that
/// decides what "the current classifier set" means.
/// </summary>
public sealed class ClassifierRegistry : IClassifierRegistry
{
    private readonly Dictionary<string, ClassifierDescriptor> _byId;

    public ClassifierRegistry(IEnumerable<IFileClassifier> classifiers)
    {
        _byId = new Dictionary<string, ClassifierDescriptor>(StringComparer.Ordinal);

        foreach (var classifier in classifiers)
        {
            var descriptor = new ClassifierDescriptor(
                classifier.ClassifierId,
                classifier.Source,
                classifier.Version
            );

            // At construction, which means at startup — not the first time a stored result cannot
            // be attributed to one of two classifiers sharing an id.
            if (!_byId.TryAdd(descriptor.ClassifierId, descriptor))
                throw new InvalidOperationException(
                    $"Two classifiers share the id '{descriptor.ClassifierId}'. "
                        + "A classifier id is the provenance of every result it produces and has to be unique."
                );
        }

        All = _byId
            .Values.OrderBy(entry => entry.Source)
            .ThenBy(entry => entry.ClassifierId, StringComparer.Ordinal)
            .ToArray();
        Fingerprint = ComputeFingerprint(All);

        var handled = All.Select(entry => entry.Source).ToHashSet();

        UnhandledSources = Enum.GetValues<DataSource>()
            .Where(source => source != DataSource.None && !handled.Contains(source))
            .ToArray();
    }

    public IReadOnlyList<ClassifierDescriptor> All { get; }

    public string Fingerprint { get; }

    public IReadOnlyList<DataSource> UnhandledSources { get; }

    public ClassifierDescriptor? Find(string classifierId) => _byId.GetValueOrDefault(classifierId);

    /// <summary>
    /// Hashed rather than concatenated: the set is sixty-odd entries and this value is stored on
    /// every classification row, where a kilobyte of classifier names per entry would cost more
    /// than the rest of the row put together.
    /// </summary>
    private static string ComputeFingerprint(IReadOnlyList<ClassifierDescriptor> all)
    {
        var input = string.Join('|', all.Select(entry => $"{entry.ClassifierId}:{entry.Version}"));
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));

        // Sixteen hex characters. A fingerprint only ever has to differ from the one before it,
        // and nothing adversarial chooses the classifier set.
        return Convert.ToHexStringLower(hash)[..16];
    }
}
