using Fip.Strive.Application.Features.Classification.Models;

namespace Fip.Strive.Application.Features.Classification.Services.Contracts;

/// <summary>
/// Re-runs the classifier set over one entry and reports every verdict, matches and rejections
/// alike. The answer to "why does nothing recognise this file", computed on demand because storing
/// it would mean a row per classifier per entry.
/// </summary>
public interface IEntryDiagnoser
{
    Task<EntryDiagnosis?> DiagnoseAsync(string hash, CancellationToken cancellationToken = default);
}
