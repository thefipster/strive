using Fip.Strive.Application.Features.Classification.Classifiers.Base;
using Fip.Strive.Application.Features.Classification.Models;

namespace Fip.Strive.Application.Features.Classification.Classifiers.Withings;

/// <summary>
/// Withings blood pressure readings. The header quotes one column name and not the others, which
/// is Withings' own formatting and is matched as written.
/// </summary>
public sealed class WithingsBloodPressureClassifier()
    : CsvClassifier(
        DataSource.WithingsBloodPressure,
        DataSpan.Multi,
        "Date,\"Heart rate\",Systolic,Diastolic,Comments",
        ",",
        0
    );

/// <summary>
/// The catch-all <c>type,date,value</c> export. Three generic column names, so the date column is
/// required to parse — otherwise any file whose first line happened to read <c>type,date,value</c>
/// would be claimed.
/// </summary>
public sealed class WithingsOtherClassifier()
    : CsvClassifier(DataSource.WithingsOther, DataSpan.Multi, "type,date,value", ",", 1);

/// <summary>
/// The ECG signal index. Classified but deliberately not extracted — the waveform itself is a
/// step 4 deferral, and this is what keeps it visible rather than lost.
/// </summary>
public sealed class WithingsSignalClassifier()
    : CsvClassifier(
        DataSource.WithingsSignal,
        DataSpan.Multi,
        "date,type,frequency,duration,wearposition,signal,doctor_assessment,doctor_name,checkup_date",
        ",",
        0
    );
