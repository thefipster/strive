namespace Fip.Strive.Application.Features.Classification.Models;

/// <summary>
/// How much time the file's contents cover. Step 4 needs this to decide which bucket a file's
/// observations hang off before it has parsed a single record.
/// </summary>
/// <remarks>
/// Named for the span rather than the date so it does not collide with <c>MudBlazor.DateRange</c>,
/// which the pages import globally. The members are the legacy <c>DateRanges</c>.
/// </remarks>
public enum DataSpan
{
    Unknown,

    /// <summary>One activity or recording — a run, a training session, an orthostatic test.</summary>
    Session,

    /// <summary>One calendar day.</summary>
    Day,

    /// <summary>Many days in one file; the file itself carries no single meaningful timestamp.</summary>
    Multi,
}
