using Fip.Strive.Application.Features.Jobs.Models;
using Fip.Strive.Application.Features.Jobs.Services.Contracts;

namespace Fip.Strive.Application.Features.Jobs.Services;

/// <summary>
/// Every registered handler's identity, and nothing else. Fed with
/// <see cref="JobComponent"/> values rather than handlers, so that a handler is free to depend on
/// the queue it feeds — see <see cref="IJobComponentSource"/> for why that matters.
/// </summary>
public sealed class JobRegistry : IJobRegistry
{
    private readonly Dictionary<string, JobComponent> _byKind;

    public JobRegistry(IEnumerable<JobComponent> components)
    {
        _byKind = new Dictionary<string, JobComponent>(StringComparer.Ordinal);

        foreach (var component in components)
        {
            // Thrown at construction, which means at startup, rather than the first time a job of
            // the ambiguous kind happens to be claimed.
            if (!_byKind.TryAdd(component.Kind, component))
                throw new InvalidOperationException(
                    $"Two job handlers claim the kind '{component.Kind}': "
                        + $"{_byKind[component.Kind].ComponentId} and {component.ComponentId}."
                );
        }
    }

    public IReadOnlyCollection<JobComponent> All => _byKind.Values;

    public JobComponent Resolve(string kind) =>
        _byKind.TryGetValue(kind, out var component)
            ? component
            : throw new InvalidOperationException(
                $"No job handler is registered for the kind '{kind}'. A row of this kind exists, "
                    + "so either its handler was removed or its registration is missing."
            );
}
