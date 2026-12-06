namespace Fip.Strive.Application.Features.Classification.Models;

/// <summary>
/// A classifier's identity without the classifier, held by the registry. Mirrors what
/// <c>JobComponent</c> does for job handlers, and for the same reason: the registry is a singleton
/// and must not retain a scoped instance.
/// </summary>
public sealed record ClassifierDescriptor(string ClassifierId, DataSource Source, int Version)
{
    public override string ToString() => $"{ClassifierId} v{Version}";
}
