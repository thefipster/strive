using Fip.Strive.Application.Features.Catalog.Models;
using Fip.Strive.Application.Features.Catalog.Services.Contracts;
using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services.Contracts;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Fip.Strive.Web.Components.Pages;

public partial class CatalogPage
{
    private const string AnyState = "any";
    private const string UnclassifiedState = "unclassified";

    /// <summary>
    /// Keyed by the value that goes in the dropdown, which for three of the four is a confidence
    /// name — so the parse below is the whole mapping and there is no second list to keep in step.
    /// </summary>
    private static readonly IReadOnlyList<KeyValuePair<string, string>> StateOptions =
    [
        new(AnyState, "Any"),
        new(nameof(ClassificationConfidence.Confident), "Classified"),
        new(nameof(ClassificationConfidence.Ambiguous), "Ambiguous"),
        new(nameof(ClassificationConfidence.Unknown), "Unknown"),
        new(UnclassifiedState, "Not looked at yet"),
    ];

    [Inject]
    private ICatalogReader Catalog { get; set; } = default!;

    [Inject]
    private IClassifierRegistry Registry { get; set; } = default!;

    /// <summary>
    /// Set by the coverage matrix's per-source links, so a count on that page is a way into the
    /// entries behind it rather than just a number.
    /// </summary>
    [SupplyParameterFromQuery(Name = "source")]
    private string? SourceParameter { get; set; }

    private MudTable<CatalogEntryRow>? _table;
    private IReadOnlyList<OccurrenceRow>? _occurrences;
    private CatalogEntryRow? _selected;
    private string? _search;
    private string _state = AnyState;
    private DataSource? _source;
    private bool _detailOpen;

    /// <summary>Only sources something can actually recognise; an unhandled one filters to nothing.</summary>
    private IEnumerable<DataSource> Sources =>
        Registry.All.Select(descriptor => descriptor.Source).Order();

    protected override void OnParametersSet()
    {
        if (Enum.TryParse<DataSource>(SourceParameter, out var source))
            _source = source;
    }

    private async Task<TableData<CatalogEntryRow>> LoadAsync(
        TableState state,
        CancellationToken cancellationToken
    )
    {
        var page = await Catalog.GetEntriesAsync(
            state.Page * state.PageSize,
            state.PageSize,
            _search,
            Enum.TryParse<ClassificationConfidence>(_state, out var confidence) ? confidence : null,
            _source,
            _state == UnclassifiedState,
            cancellationToken
        );

        return new TableData<CatalogEntryRow> { Items = page.Items, TotalItems = page.TotalCount };
    }

    private async Task OnSearchChangedAsync(string? search)
    {
        _search = search;
        await ReloadAsync();
    }

    private async Task OnStateChangedAsync(string state)
    {
        _state = state;
        await ReloadAsync();
    }

    private async Task OnSourceChangedAsync(DataSource? source)
    {
        _source = source;
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        if (_table is not null)
            await _table.ReloadServerData();
    }

    private async Task ShowOccurrencesAsync(CatalogEntryRow entry)
    {
        _selected = entry;
        _occurrences = null;
        _detailOpen = true;

        _occurrences = await Catalog.GetOccurrencesAsync(entry.Hash);
    }
}
