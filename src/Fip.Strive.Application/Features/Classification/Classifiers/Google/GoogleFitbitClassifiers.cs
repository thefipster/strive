using Fip.Strive.Application.Features.Classification.Classifiers.Base;
using Fip.Strive.Application.Features.Classification.Models;
using Fip.Strive.Application.Features.Classification.Services.Contracts;

namespace Fip.Strive.Application.Features.Classification.Classifiers.Google;

/// <summary>
/// The Google Takeout export of Fitbit data: one CSV per metric, each identified by an exact
/// header line. Twenty-eight of them, and nothing but the header distinguishes
/// <c>timestamp,steps</c> from <c>timestamp,floors</c> — which is why they are grouped here rather
/// than spread over twenty-eight files that would each be two lines long.
/// </summary>
public sealed class GoogleFitbitActiveMinutesClassifier()
    : CsvClassifier(
        DataSource.GoogleFitbitActiveMinutes,
        DataSpan.Multi,
        "timestamp,light,moderate,very"
    );

public sealed class GoogleFitbitActiveZoneMinutesClassifier()
    : CsvClassifier(
        DataSource.GoogleFitbitActiveZoneMinutes,
        DataSpan.Multi,
        "timestamp,heart rate zone,total minutes"
    );

public sealed class GoogleFitbitActivityLevelClassifier()
    : CsvClassifier(DataSource.GoogleFitbitActivityLevel, DataSpan.Multi, "timestamp,level");

public sealed class GoogleFitbitAltitudeClassifier()
    : CsvClassifier(DataSource.GoogleFitbitAltitude, DataSpan.Multi, "timestamp,gain");

public sealed class GoogleFitbitCaloriesClassifier()
    : CsvClassifier(DataSource.GoogleFitbitCalories, DataSpan.Multi, "timestamp,calories");

public sealed class GoogleFitbitCaloriesHeartrateZoneClassifier()
    : CsvClassifier(
        DataSource.GoogleFitbitCaloriesHeartrateZone,
        DataSpan.Multi,
        "timestamp,heart rate zone type,kcal"
    );

public sealed class GoogleFitbitDailyHeartrateVariabilityClassifier()
    : CsvClassifier(
        DataSource.GoogleFitbitDailyHeartrateVariability,
        DataSpan.Multi,
        "timestamp,average heart rate variability milliseconds,non rem heart rate beats per minute,entropy,deep sleep root mean square of successive differences milliseconds"
    );

public sealed class GoogleFitbitDailyOxygenSaturationClassifier()
    : CsvClassifier(
        DataSource.GoogleFitbitDailyOxygenSaturation,
        DataSpan.Multi,
        "timestamp,average percentage,lower bound percentage,upper bound percentage,baseline percentage,standard deviation percentage"
    );

public sealed class GoogleFitbitDemographicVo2MaxClassifier()
    : CsvClassifier(
        DataSource.GoogleFitbitDemographicVo2Max,
        DataSpan.Multi,
        "timestamp,demographic vo2max"
    );

public sealed class GoogleFitbitDistanceClassifier()
    : CsvClassifier(DataSource.GoogleFitbitDistance, DataSpan.Multi, "timestamp,distance");

public sealed class GoogleFitbitFloorsClassifier()
    : CsvClassifier(DataSource.GoogleFitbitFloors, DataSpan.Multi, "timestamp,floors");

public sealed class GoogleFitbitGpsLocationClassifier()
    : CsvClassifier(
        DataSource.GoogleFitbitGpsLocation,
        DataSpan.Day,
        "timestamp,latitude,longitude,altitude"
    );

public sealed class GoogleFitbitHeartrateNotificationClassifier()
    : CsvClassifier(
        DataSource.GoogleFitbitHeartrateNotification,
        DataSpan.Multi,
        "timestamp,heart rate notification type,heart rate threshold beats per minute,heart rate trigger value beats per minute"
    );

public sealed class GoogleFitbitHeartrateVariabilityClassifier()
    : CsvClassifier(
        DataSource.GoogleFitbitHeartrateVariability,
        DataSpan.Multi,
        "timestamp,root mean square of successive differences milliseconds,standard deviation milliseconds"
    );

public sealed class GoogleFitbitLivePaceClassifier()
    : CsvClassifier(
        DataSource.GoogleFitbitLivePace,
        DataSpan.Multi,
        "timestamp,steps,distance millimeters,altitude gain millimeters"
    );

public sealed class GoogleFitbitOxygenSaturationClassifier()
    : CsvClassifier(
        DataSource.GoogleFitbitOxygenSaturation,
        DataSpan.Multi,
        "timestamp,oxygen saturation percentage"
    );

public sealed class GoogleFitbitRespiratoryRateClassifier()
    : CsvClassifier(
        DataSource.GoogleFitbitRespiratoryRate,
        DataSpan.Multi,
        "timestamp,breaths per minute"
    );

public sealed class GoogleFitbitRespiratoryRateSleepSummaryClassifier()
    : CsvClassifier(
        DataSource.GoogleFitbitRespiratoryRateSleepSummary,
        DataSpan.Multi,
        "timestamp,deep sleep stats - milli breaths per minute,deep sleep stats - standard deviation milli breaths per minute,deep sleep stats - signal to noise,light sleep stats - milli breaths per minute,light sleep stats - standard deviation milli breaths per minute,light sleep stats - signal to noise,rem sleep stats - milli breaths per minute,rem sleep stats - standard deviation milli breaths per minute,rem sleep stats - signal to noise,full sleep stats - milli breaths per minute,full sleep stats - standard deviation milli breaths per minute,full sleep stats - signal to noise"
    );

public sealed class GoogleFitbitRunVo2MaxClassifier()
    : CsvClassifier(DataSource.GoogleFitbitRunVo2Max, DataSpan.Multi, "timestamp,run VO2 max");

public sealed class GoogleFitbitSedentaryPeriodClassifier()
    : CsvClassifier(DataSource.GoogleFitbitSedentaryPeriod, DataSpan.Day, "start time,end time");

public sealed class GoogleFitbitStepsClassifier()
    : CsvClassifier(DataSource.GoogleFitbitSteps, DataSpan.Multi, "timestamp,steps");

public sealed class GoogleFitbitSwimLengthClassifier()
    : CsvClassifier(
        DataSource.GoogleFitbitSwimLength,
        DataSpan.Multi,
        "timestamp,lap time,stroke count,stroke type"
    );

public sealed class GoogleFitbitWeightClassifier()
    : CsvClassifier(DataSource.GoogleFitbitWeight, DataSpan.Multi, "timestamp,weight grams");

public sealed class GoogleFitbitUserExercisesClassifier()
    : CsvClassifier(
        DataSource.GoogleFitbitUserExercises,
        DataSpan.Multi,
        "exercise_id,exercise_start,exercise_end,utc_offset,exercise_created,exercise_last_updated,activity_name,log_type,pool_length,pool_length_unit,intervals,distance_units,tracker_total_calories,tracker_total_steps,tracker_total_distance_mm,tracker_total_altitude_mm,tracker_avg_heart_rate,tracker_peak_heart_rate,tracker_avg_pace_mm_per_second,tracker_avg_speed_mm_per_second,tracker_peak_speed_mm_per_second,tracker_auto_stride_run_mm,tracker_auto_stride_walk_mm,tracker_swim_lengths,tracker_pool_length,tracker_pool_length_unit,tracker_cardio_load,manually_logged_total_calories,manually_logged_total_steps,manually_logged_total_distance_mm,manually_logged_pool_length,manually_logged_pool_length_unit,events"
    );

public sealed class GoogleFitbitUserSleepClassifier()
    : CsvClassifier(
        DataSource.GoogleFitbitUserSleep,
        DataSpan.Multi,
        "sleep_id,sleep_type,minutes_in_sleep_period,minutes_after_wake_up,minutes_to_fall_asleep,minutes_asleep,minutes_awake,minutes_longest_awakening,minutes_to_persistent_sleep,start_utc_offset,sleep_start,end_utc_offset,sleep_end,data_source,sleep_created,sleep_last_updated"
    );

public sealed class GoogleFitbitUserSleepScoreClassifier()
    : CsvClassifier(
        DataSource.GoogleFitbitUserSleepScore,
        DataSpan.Multi,
        "sleep_id,sleep_score_id,data_source,score_utc_offset,score_time,overall_score,duration_score,composition_score,revitalization_score,sleep_time_minutes,deep_sleep_minutes,rem_sleep_percent,resting_heart_rate,sleep_goal_minutes,waso_count_long_wakes,waso_count_all_wake_time,restlessness_normalized,hr_below_resting_hr,sleep_score_created,sleep_score_last_updated"
    );

public sealed class GoogleFitbitUserSleepStagesClassifier()
    : CsvClassifier(
        DataSource.GoogleFitbitUserSleepStages,
        DataSpan.Multi,
        "sleep_id,sleep_stage_id,sleep_stage_type,start_utc_offset,sleep_stage_start,end_utc_offset,sleep_stage_end,data_source,sleep_stage_created,sleep_stage_last_updated"
    );

/// <summary>
/// The one Fitbit CSV whose span depends on where the file sat rather than on its header: the same
/// <c>timestamp,beats per minute</c> shape is exported both per day and as a multi-day roll-up, and
/// only the path says which.
/// </summary>
public sealed class GoogleFitbitHeartrateClassifier : IFileClassifier
{
    private const string Header = "timestamp,beats per minute";

    public DataSource Source => DataSource.GoogleFitbitHeartrate;

    public int Version => 1;

    public ClassifierVerdict Classify(FileProbe probe)
    {
        var lines = probe.TakeLines(2);

        if (lines is null)
            return ClassifierVerdict.Reject("Couldn't get two lines.");

        if (Header != lines[0].TrimStart('﻿'))
            return ClassifierVerdict.Reject("Couldn't match header.");

        if (!ProbeDates.TryFromCsvCell(lines[1], ",", 0, out var timestamp))
            return ClassifierVerdict.Reject("Couldn't read a date from column 0.");

        // The prototype asked this of the single path it had. A blob reachable by several paths is
        // the daily roll-up if any of them says so.
        var span = probe.HasPathSegment("daily") ? DataSpan.Multi : DataSpan.Day;

        return ClassifierVerdict.Match(span, timestamp);
    }
}
