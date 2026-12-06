using System.Reflection;
using Fip.Strive.Application.Features.Classification.Services.Contracts;

namespace Fip.Strive.Application.Features.Classification.Services;

/// <summary>
/// The classifier set, discovered from this assembly rather than listed. Sixty-one registrations
/// written out by hand would be sixty-one chances to add a classifier and forget to register it —
/// and a classifier nobody registered is indistinguishable from one that never matches.
/// </summary>
public static class ClassifierCatalog
{
    /// <summary>
    /// Every concrete <see cref="IFileClassifier"/> in this assembly, in a stable order. Nothing
    /// depends on the order — every classifier runs and all verdicts are kept — but a stable one
    /// makes a diagnosis reproducible and two logs comparable.
    /// </summary>
    public static IReadOnlyList<Type> Types { get; } =
        typeof(ClassifierCatalog)
            .Assembly.GetTypes()
            .Where(IsClassifier)
            .OrderBy(type => type.FullName, StringComparer.Ordinal)
            .ToArray();

    private static bool IsClassifier(Type type) =>
        type is { IsAbstract: false, IsInterface: false, IsGenericTypeDefinition: false }
        && typeof(IFileClassifier).IsAssignableFrom(type);

    /// <summary>
    /// Instantiates the set directly. The application resolves classifiers from DI; this exists so
    /// a test can exercise the real set without standing up a container, and so the discovery it
    /// exercises is the same discovery the application uses rather than a copy of the predicate.
    /// </summary>
    public static IReadOnlyList<IFileClassifier> Create() =>
        Types.Select(type => (IFileClassifier)Activator.CreateInstance(type)!).ToArray();
}
