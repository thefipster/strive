using Fip.Strive.Application.Features.Classification.Classifiers.Base;
using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services.Contracts;

namespace Fip.Strive.Application.Features.Classification.Classifiers.Polar;

/// <summary>
/// A day of activity samples, or its summary. Either property satisfies the file — the export
/// splits the two across releases — but the version marker and the date are always there.
/// </summary>
public sealed class PolarFlowActivityClassifier : IFileClassifier
{
    private static readonly HashSet<string> Required = new(StringComparer.OrdinalIgnoreCase)
    {
        "exportVersion",
        "date",
    };

    public DataSource Source => DataSource.PolarFlowActivity;

    public int Version => 1;

    public ClassifierVerdict Classify(FileProbe probe)
    {
        if (probe.JsonValues is not { } values)
            return ClassifierVerdict.Reject("Couldn't find valid json.");

        if (!Required.IsSubsetOf(values.Keys))
            return ClassifierVerdict.Reject("Couldn't find required properties.");

        if (!values.ContainsKey("samples") && !values.ContainsKey("summary"))
            return ClassifierVerdict.Reject("Couldn't find any needed properties.");

        if (!ProbeDates.TryParse(values["date"], out var timestamp))
            return ClassifierVerdict.Reject("Couldn't find date value.");

        return ClassifierVerdict.Match(DataSpan.Day, timestamp);
    }
}

/// <summary>24/7 optical heart rate, a device-day at a time.</summary>
public sealed class PolarFlow247OhrClassifier : IFileClassifier
{
    private static readonly HashSet<string> Required = new(StringComparer.OrdinalIgnoreCase)
    {
        "deviceDays",
        "userId",
        "deviceId",
        "date",
        "samples",
    };

    public DataSource Source => DataSource.PolarFlow247Ohr;

    public int Version => 1;

    public ClassifierVerdict Classify(FileProbe probe)
    {
        if (probe.JsonValues is not { } values)
            return ClassifierVerdict.Reject("Couldn't find valid json.");

        if (!Required.IsSubsetOf(values.Keys))
            return ClassifierVerdict.Reject("Couldn't find required properties.");

        if (!ProbeDates.TryParse(values["date"], out var timestamp))
            return ClassifierVerdict.Reject("Couldn't find date value.");

        // Multi, and still timestamped: the export nests several device-days under one file, and
        // the top-level date names the first of them. The prototype reported both; so does this.
        return ClassifierVerdict.Match(DataSpan.Multi, timestamp);
    }
}

/// <summary>Peak-to-peak intervals, the irregular series step 4's volume gate is sized for.</summary>
public sealed class PolarFlowPpiClassifier : IFileClassifier
{
    private static readonly HashSet<string> Required = new(StringComparer.OrdinalIgnoreCase)
    {
        "date",
        "devicePpiSamplesList",
    };

    public DataSource Source => DataSource.PolarFlowPpi;

    public int Version => 1;

    public ClassifierVerdict Classify(FileProbe probe)
    {
        if (probe.JsonValues is not { } values)
            return ClassifierVerdict.Reject("Couldn't find valid json.");

        if (!Required.IsSubsetOf(values.Keys))
            return ClassifierVerdict.Reject("Couldn't find required properties.");

        if (!ProbeDates.TryParse(values["date"], out var timestamp))
            return ClassifierVerdict.Reject("Couldn't find date value.");

        return ClassifierVerdict.Match(DataSpan.Multi, timestamp);
    }
}

public sealed class PolarFlowTargetClassifier : IFileClassifier
{
    private static readonly HashSet<string> Required = new(StringComparer.OrdinalIgnoreCase)
    {
        "exportVersion",
        "done",
        "name",
        "startTime",
    };

    public DataSource Source => DataSource.PolarFlowTarget;

    public int Version => 1;

    public ClassifierVerdict Classify(FileProbe probe)
    {
        if (probe.JsonValues is not { } values)
            return ClassifierVerdict.Reject("Couldn't find valid json.");

        if (!Required.IsSubsetOf(values.Keys))
            return ClassifierVerdict.Reject("Couldn't find required properties.");

        if (!ProbeDates.TryParse(values["startTime"], out var timestamp))
            return ClassifierVerdict.Reject("Couldn't find date value.");

        return ClassifierVerdict.Match(DataSpan.Session, timestamp);
    }
}

public sealed class PolarFlowTrainingClassifier : IFileClassifier
{
    private static readonly HashSet<string> Required = new(StringComparer.OrdinalIgnoreCase)
    {
        "exportVersion",
        "startTime",
        "stopTime",
        "duration",
    };

    public DataSource Source => DataSource.PolarFlowTraining;

    public int Version => 1;

    public ClassifierVerdict Classify(FileProbe probe)
    {
        if (probe.JsonValues is not { } values)
            return ClassifierVerdict.Reject("Couldn't find valid json.");

        if (!Required.IsSubsetOf(values.Keys))
            return ClassifierVerdict.Reject("Couldn't find required properties.");

        if (!ProbeDates.TryParse(values["startTime"], out var timestamp))
            return ClassifierVerdict.Reject("Couldn't find date value.");

        return ClassifierVerdict.Match(DataSpan.Session, timestamp);
    }
}

public sealed class PolarFlowSleepResultClassifier : IFileClassifier
{
    private static readonly HashSet<string> Required = new(StringComparer.OrdinalIgnoreCase)
    {
        "night",
        "evaluation",
        "sleepType",
        "sleepSpan",
        "asleepDuration",
    };

    public DataSource Source => DataSource.PolarFlowSleepResult;

    public int Version => 1;

    public ClassifierVerdict Classify(FileProbe probe)
    {
        if (probe.JsonValues is not { } values)
            return ClassifierVerdict.Reject("Couldn't find valid json.");

        if (!Required.IsSubsetOf(values.Keys))
            return ClassifierVerdict.Reject("Couldn't find required properties.");

        if (!ProbeDates.TryParse(values["night"], out var timestamp))
            return ClassifierVerdict.Reject("Couldn't find date value.");

        return ClassifierVerdict.Match(DataSpan.Multi, timestamp);
    }
}

public sealed class PolarFlowSleepScoreClassifier : IFileClassifier
{
    private static readonly HashSet<string> Required = new(StringComparer.OrdinalIgnoreCase)
    {
        "night",
        "sleepScoreResult",
        "sleepScore",
        "sleepTimeOwnTargetScore",
        "sleepTimeRecommendationScore",
    };

    public DataSource Source => DataSource.PolarFlowSleepScore;

    public int Version => 1;

    public ClassifierVerdict Classify(FileProbe probe)
    {
        if (probe.JsonValues is not { } values)
            return ClassifierVerdict.Reject("Couldn't find valid json.");

        if (!Required.IsSubsetOf(values.Keys))
            return ClassifierVerdict.Reject("Couldn't find required properties.");

        if (!ProbeDates.TryParse(values["night"], out var timestamp))
            return ClassifierVerdict.Reject("Couldn't find date value.");

        return ClassifierVerdict.Match(DataSpan.Multi, timestamp);
    }
}

/// <summary>
/// The calendar export. Reads <see cref="FileProbe.JsonTags"/> rather than the values, because
/// the properties it keys on hold objects and arrays — present, with no scalar to read.
/// </summary>
public sealed class PolarFlowCalendarItemsClassifier : IFileClassifier
{
    private static readonly HashSet<string> Required = new(StringComparer.OrdinalIgnoreCase)
    {
        "exportVersion",
        "perceivedRecovery",
        "physicalInformations",
    };

    public DataSource Source => DataSource.PolarFlowCalendarItems;

    public int Version => 1;

    public ClassifierVerdict Classify(FileProbe probe)
    {
        if (probe.JsonTags is not { } tags)
            return ClassifierVerdict.Reject("Couldn't find valid json.");

        return Required.IsSubsetOf(tags)
            ? ClassifierVerdict.Match(DataSpan.Multi)
            : ClassifierVerdict.Reject("Couldn't find required properties.");
    }
}

public sealed class PolarFlowGenericPeriodTemperatureClassifier()
    : PolarGenericPeriodClassifier(
        DataSource.PolarFlowGenericPeriodTemperature,
        "7",
        "temperatureMeasurementSamples"
    );

public sealed class PolarFlowGenericPeriodSkinContactClassifier()
    : PolarGenericPeriodClassifier(
        DataSource.PolarFlowGenericPeriodSkinContact,
        "8",
        "skinContactChanges"
    );

public sealed class PolarFlowGenericPeriodEcgClassifier()
    : PolarGenericPeriodClassifier(DataSource.PolarFlowGenericPeriodEcg, "10", "rriMs");

public sealed class PolarFlowGenericPeriodSpo2Classifier()
    : PolarGenericPeriodClassifier(
        DataSource.PolarFlowGenericPeriodSpo2,
        "11",
        "bloodOxygenPercent"
    );

public sealed class PolarFlowOrthostaticTestClassifier()
    : JsonClassifier(
        DataSource.PolarFlowOrthostaticTest,
        DataSpan.Day,
        ["startTime", "orthostaticTestResult", "rrAvgSupine", "rrMinStandup"],
        "startTime"
    );

public sealed class PolarFlowSleepWakeClassifier()
    : JsonClassifier(
        DataSource.PolarFlowSleepWake,
        DataSpan.Multi,
        ["night", "sleepWake", "sleepStateChanges", "sleepWakeStateChangeModels"],
        "night"
    );

public sealed class PolarFlowNightlyRecoveryClassifier()
    : JsonClassifier(
        DataSource.PolarFlowNightlyRecovery,
        DataSpan.Multi,
        ["night", "sleepTip", "vitalityTip", "exerciseTip"],
        "night"
    );

public sealed class PolarFlowNightlyRecoveryBlobClassifier()
    : JsonClassifier(
        DataSource.PolarFlowNightlyRecoveryBlob,
        DataSpan.Multi,
        ["hrvData", "startTime", "samplingIntervalInMillis", "samples"],
        "startTime"
    );
