using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services.Contracts;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Fip.Strive.Web.Components.Pages;

/// <summary>
/// The successor of the prototype's <c>/filehandler</c> page: sources against the components that
/// recognise them, with the catalog's own counts next to each, so a format nobody handles is a row
/// on the screen rather than a file that quietly never shows up anywhere.
/// </summary>
public partial class CoveragePage
{
    [Inject]
    private IClassificationReader Reader { get; set; } = default!;

    [Inject]
    private IClassificationScheduler Scheduler { get; set; } = default!;

    [Inject]
    private IClassifierRegistry Registry { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    [Inject]
    private ILogger<CoveragePage> Logger { get; set; } = default!;

    private IReadOnlyList<CoverageRow>? _rows;
    private ClassificationTotals? _totals;
    private string? _filter;
    private bool _gapsOnly;
    private bool _busy;

    private int _classifierCount;
    private string _fingerprint = string.Empty;

    protected override async Task OnInitializedAsync()
    {
        _classifierCount = Registry.All.Count;
        _fingerprint = Registry.Fingerprint;

        await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        _totals = await Reader.GetTotalsAsync();
        _rows = await Reader.GetCoverageAsync();
    }

    private bool Matches(CoverageRow row)
    {
        if (_gapsOnly && row.HasClassifier)
            return false;

        if (string.IsNullOrWhiteSpace(_filter))
            return true;

        return row.Source.ToString().Contains(_filter, StringComparison.OrdinalIgnoreCase);
    }

    private Task QueuePendingAsync() =>
        RunAsync(Scheduler.QueueUnclassifiedAsync, queued =>
            queued == 0 ? "Nothing to classify." : $"{queued} entries queued."
        );

    private Task QueueAllAsync() =>
        RunAsync(Scheduler.QueueAllAsync, queued =>
            $"{queued} entries queued for reclassification."
        );

    /// <summary>
    /// Awaited on the circuit, unlike the work it queues. Writing a unit per catalog entry is tens
    /// of statements rather than a run, and it is idempotent — a tab closed half-way leaves some
    /// units queued and the rest unqueued, which the next press or the next start finishes. The
    /// classification itself is a job and nothing here waits on it.
    /// </summary>
    private async Task RunAsync(Func<CancellationToken, Task<int>> queue, Func<int, string> message)
    {
        _busy = true;

        try
        {
            var queued = await queue(CancellationToken.None);

            Snackbar.Add(message(queued), Severity.Info);
            await RefreshAsync();
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "Queueing classification work failed");
            Snackbar.Add("Queueing failed; see the log.", Severity.Error);
        }
        finally
        {
            _busy = false;
        }
    }

    private static string Range(CoverageRow row)
    {
        if (row.EarliestTimestamp is not { } earliest || row.LatestTimestamp is not { } latest)
            return "—";

        return earliest.Date == latest.Date ? earliest.ToString("d") : $"{earliest:d} – {latest:d}";
    }
}
