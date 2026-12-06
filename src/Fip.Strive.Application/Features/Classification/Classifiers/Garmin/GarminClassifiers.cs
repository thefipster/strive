using Fip.Strive.Application.Features.Classification.Classifiers.Base;
using Fip.Strive.Application.Features.Classification.Models;

namespace Fip.Strive.Application.Features.Classification.Classifiers.Garmin;

/// <summary>Garmin Connect's sleep export.</summary>
public sealed class GarminSleepDataClassifier()
    : JsonClassifier(
        DataSource.GarminSleepData,
        DataSpan.Multi,
        [
            "sleepStartTimestampGMT",
            "calendarDate",
            "sleepEndTimestampGMT",
            "sleepWindowConfirmationType",
            "deepSleepSeconds",
        ],
        "calendarDate"
    );

/// <summary>Garmin's user daily summary file.</summary>
public sealed class GarminUdsFileClassifier()
    : JsonClassifier(
        DataSource.GarminUdsFile,
        DataSpan.Multi,
        ["userProfilePK", "uuid", "calendarDate", "durationInMilliseconds", "totalKilocalories"],
        "calendarDate"
    );
