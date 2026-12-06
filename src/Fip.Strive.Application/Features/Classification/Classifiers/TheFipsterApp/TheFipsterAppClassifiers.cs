using Fip.Strive.Application.Features.Classification.Classifiers.Base;
using Fip.Strive.Application.Features.Classification.Models;

namespace Fip.Strive.Application.Features.Classification.Classifiers.TheFipsterApp;

/// <summary>Bodyweight entries recorded by hand in the owner's own app.</summary>
public sealed class TheFipsterAppWeightClassifier()
    : JsonClassifier(DataSource.TheFipsterAppWeight, DataSpan.Multi, ["Weight", "Reason", "Date"]);

/// <summary>The same app's plog: a two-column CSV of dated entries.</summary>
public sealed class TheFipsterAppPlogClassifier()
    : CsvClassifier(DataSource.TheFipsterAppPlog, DataSpan.Multi, "pdate,ptime");
