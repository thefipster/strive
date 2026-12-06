using Fip.Strive.Application.Features.Classification.Models;

namespace Fip.Strive.Application.Features.Classification.Services.Contracts;

public interface IClassificationWriter
{
    /// <summary>
    /// Replaces this entry's classification and its matches in one transaction. Replace rather
    /// than append: a re-run's answer supersedes the previous one outright, and leaving the old
    /// matches behind would make a de-registered classifier's claim immortal.
    /// </summary>
    Task SaveAsync(ClassificationReport report, CancellationToken cancellationToken = default);
}
