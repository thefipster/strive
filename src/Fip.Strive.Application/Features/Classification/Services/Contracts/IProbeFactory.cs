using Fip.Strive.Application.Features.Classification.Models;

namespace Fip.Strive.Application.Features.Classification.Services.Contracts;

/// <summary>
/// Builds a probe for a catalog entry: a bounded head read from the blob store, plus every path
/// the content was filed under, which is the only place a path-dependent classifier can get one
/// now that content is addressed by hash.
/// </summary>
public interface IProbeFactory
{
    /// <summary>
    /// Returns null when the entry's blob is missing from disk — a catalogued hash with no bytes
    /// is a storage fault, and the job reports it as one rather than classifying an empty probe as
    /// unknown.
    /// </summary>
    Task<FileProbe?> CreateAsync(string hash, CancellationToken cancellationToken = default);
}
