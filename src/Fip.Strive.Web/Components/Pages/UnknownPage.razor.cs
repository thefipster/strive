using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services.Contracts;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Fip.Strive.Web.Components.Pages;

/// <summary>
/// The unknown queue. Permanently visible, as the roadmap asks: an unrecognised file is a format
/// waiting for a classifier, and the only way that stays true is if it has somewhere to wait.
/// </summary>
public partial class UnknownPage
{
    [Inject]
    private IClassificationReader Reader { get; set; } = default!;

    [Inject]
    private IEntryDiagnoser Diagnoser { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private MudTable<PendingEntryRow>? _table;
    private EntryDiagnosis? _diagnosis;
    private PendingEntryRow? _selected;
    private PendingFilter _filter = PendingFilter.NotConfident;
    private bool _detailOpen;

    /// <summary>
    /// Off by default. Sixty-one rows of "Couldn't match header." is the truthful answer and a
    /// useless one; the matches and whatever the probe could not read are what a person is after.
    /// </summary>
    private bool _allVerdicts;

    private async Task<TableData<PendingEntryRow>> LoadAsync(
        TableState state,
        CancellationToken cancellationToken
    )
    {
        var page = await Reader.GetPendingAsync(
            state.Page * state.PageSize,
            state.PageSize,
            _filter,
            cancellationToken
        );

        return new TableData<PendingEntryRow> { Items = page.Items, TotalItems = page.TotalCount };
    }

    private async Task OnFilterChangedAsync(PendingFilter filter)
    {
        _filter = filter;

        if (_table is not null)
            await _table.ReloadServerData();
    }

    private async Task DiagnoseAsync(PendingEntryRow entry)
    {
        _selected = entry;
        _diagnosis = null;
        _detailOpen = true;

        _diagnosis = await Diagnoser.DiagnoseAsync(entry.Hash);

        if (_diagnosis is null)
        {
            _detailOpen = false;
            Snackbar.Add("This entry has no blob in the store.", Severity.Error);
        }
    }

    private bool Interesting(DiagnosisRow row) =>
        _allVerdicts || row.IsMatch || row.Rejection?.StartsWith("The classifier failed") == true;
}
