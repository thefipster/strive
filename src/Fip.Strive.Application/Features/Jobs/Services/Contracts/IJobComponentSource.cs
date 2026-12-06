using Fip.Strive.Application.Features.Jobs.Models;

namespace Fip.Strive.Application.Features.Jobs.Services.Contracts;

/// <summary>
/// A handler type that declares its own identity, so registration can hand
/// <see cref="IJobRegistry"/> a <see cref="JobComponent"/> without constructing anything.
/// </summary>
/// <remarks>
/// <para>
/// Static, and separate from <see cref="IJobHandler"/>, for one reason: a handler may depend on
/// the queue it feeds. Unpacking queues classification, so <c>UnpackJobHandler</c> takes the
/// classification scheduler, which takes <see cref="IJobQueue"/>, which takes the registry. A
/// registry that read three constants off handler <em>instances</em> would close that into a
/// dependency cycle the container refuses to build — and the cycle would reappear with every
/// later stage that queues its successor.
/// </para>
/// <para>
/// Only the real handlers implement it. A test stub that carries its identity on the instance —
/// which is the point of a stub whose version varies per test — hands its component over
/// directly instead.
/// </para>
/// </remarks>
public interface IJobComponentSource
{
    static abstract JobComponent Component { get; }
}
