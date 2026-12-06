using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services.Contracts;
using Fip.Strive.Application.Features.Storage.Services.Contracts;
using Fip.Strive.Application.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace Fip.Strive.Application.Features.Classification.Services;

/// <summary>
/// Reads one short head per catalog entry and pairs it with the paths the content was filed under.
/// </summary>
public sealed class ProbeFactory(StriveContext context, IBlobStore blobs) : IProbeFactory
{
    public async Task<FileProbe?> CreateAsync(
        string hash,
        CancellationToken cancellationToken = default
    )
    {
        if (!blobs.Exists(hash))
            return null;

        // Indexed on package_files.Hash. One short query per entry is inherent to a per-entry work
        // unit, and the alternative — denormalising a path onto the catalog entry — would pick one
        // occurrence arbitrarily and then be wrong for the next package that introduces another.
        var paths = await context
            .PackageFiles.AsNoTracking()
            .Where(file => file.Hash == hash)
            .Select(file => file.PathInArchive)
            .Distinct()
            .ToListAsync(cancellationToken);

        var head = await ReadHeadAsync(hash, cancellationToken);

        return new FileProbe(hash, head, paths);
    }

    /// <summary>
    /// Reads up to <see cref="FileProbe.HeadBytes"/> and returns exactly what was there. A file
    /// shorter than the head is normal — several of these exports are a hundred bytes — so the
    /// buffer is trimmed rather than zero-padded, which would otherwise make a short text file
    /// look binary to the probe's null-byte test.
    /// </summary>
    private async Task<ReadOnlyMemory<byte>> ReadHeadAsync(
        string hash,
        CancellationToken cancellationToken
    )
    {
        await using var stream = blobs.OpenRead(hash);

        var buffer = new byte[FileProbe.HeadBytes];
        var read = await stream.ReadAtLeastAsync(
            buffer,
            FileProbe.HeadBytes,
            throwOnEndOfStream: false,
            cancellationToken
        );

        return buffer.AsMemory(0, read);
    }
}
