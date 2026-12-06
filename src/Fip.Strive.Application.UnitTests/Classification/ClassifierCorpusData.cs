using Fip.Strive.Application.Features.Classification.Models;

namespace Fip.Strive.Application.UnitTests.Classification;

/// <summary>
/// One minimal sample per recognised source — the smallest file each classifier should claim, with
/// the timestamp and span it should read.
/// </summary>
/// <remarks>
/// <para>
/// The prototype's round-trip tests had this shape for three vendors; this is the same idea over
/// all sixty-one, and the completeness guard in <c>ClassifierCorpusTests</c> is what keeps it that
/// way: a classifier added without a sample fails the suite.
/// </para>
/// <para>
/// The samples are hand-written rather than derived from the classifiers, so a header typed wrong
/// in a classifier shows up as a failure rather than as a test agreeing with itself. The real
/// exports in <c>testdata/</c> are exercised separately, by the integration suite.
/// </para>
/// </remarks>
public static class ClassifierCorpusData
{
    private const string Day = "2014-10-27";
    private static readonly DateTime Noon = new(2014, 10, 27, 15, 30, 0);
    private static readonly DateTime Midnight = new(2014, 10, 27, 0, 0, 0);

    /// <summary>1414368000 seconds past the epoch, which is midnight on the sample day, UTC.</summary>
    private const string EpochSeconds = "1414368000";

    public static IReadOnlyList<CorpusCase> All { get; } =
    [
        .. PolarProTrainer(),
        .. PolarFlow(),
        .. GoogleFitbit(),
        .. GoogleTimeline(),
        .. Garmin(),
        .. Collection(),
        .. RunGps(),
        .. Strava(),
        .. TheFipsterApp(),
        .. Withings(),
    ];

    private static IEnumerable<CorpusCase> PolarProTrainer() =>
        [
            new(
                DataSource.PolarProTrainerHrm,
                "polar/protrainer/14102701.hrm",
                "[Params]\nVersion=106\nMonitor=23\nSMode=111100000\nDate=20141027\nStartTime=15:30:00.0\nLength=00:42:10.0\n",
                DataSpan.Session,
                Noon
            ),
            new(
                DataSource.PolarProTrainerPdd,
                "polar/protrainer/2014.pdd",
                "[DayInfo]\n1\n20141027\t42\t310\t1\t0\t0\n",
                DataSpan.Day,
                Midnight
            ),
        ];

    private static IEnumerable<CorpusCase> PolarFlow() =>
        [
            new(
                DataSource.PolarFlowActivity,
                "polar/flow/activity-2014-10-27.json",
                $$"""{"exportVersion":"1.3","date":"{{Day}}","samples":[{"time":"00:00:00"}]}""",
                DataSpan.Day,
                Midnight
            ),
            new(
                DataSource.PolarFlow247Ohr,
                "polar/flow/247ohr.json",
                $$"""{"userId":1,"deviceId":"A","deviceDays":[{"d":1}],"date":"{{Day}}","samples":[1,2]}""",
                DataSpan.Multi,
                Midnight
            ),
            new(
                DataSource.PolarFlowPpi,
                "polar/flow/ppi.json",
                $$"""{"date":"{{Day}}","devicePpiSamplesList":[{"ppi":800}]}""",
                DataSpan.Multi,
                Midnight
            ),
            new(
                DataSource.PolarFlowTarget,
                "polar/flow/target.json",
                $$"""{"exportVersion":"1.3","done":false,"name":"Long run","startTime":"{{Day}}T15:30:00.000"}""",
                DataSpan.Session,
                Noon
            ),
            new(
                DataSource.PolarFlowTraining,
                "polar/flow/training.json",
                $$"""{"exportVersion":"1.3","startTime":"{{Day}}T15:30:00.000","stopTime":"{{Day}}T16:12:10.000","duration":"PT42M10S"}""",
                DataSpan.Session,
                Noon
            ),
            new(
                DataSource.PolarFlowSleepResult,
                "polar/flow/sleep-result.json",
                $$"""{"night":"{{Day}}","evaluation":"GOOD","sleepType":"NIGHT","sleepSpan":480,"asleepDuration":"PT7H"}""",
                DataSpan.Multi,
                Midnight
            ),
            new(
                DataSource.PolarFlowSleepScore,
                "polar/flow/sleep-score.json",
                $$"""{"night":"{{Day}}","sleepScoreResult":"OK","sleepScore":78,"sleepTimeOwnTargetScore":80,"sleepTimeRecommendationScore":75}""",
                DataSpan.Multi,
                Midnight
            ),
            new(
                DataSource.PolarFlowSleepWake,
                "polar/flow/sleep-wake.json",
                $$"""{"night":"{{Day}}","sleepWake":"ASLEEP","sleepStateChanges":[],"sleepWakeStateChangeModels":[]}""",
                DataSpan.Multi
            ),
            new(
                DataSource.PolarFlowNightlyRecovery,
                "polar/flow/nightly-recovery.json",
                $$"""{"night":"{{Day}}","sleepTip":"a","vitalityTip":"b","exerciseTip":"c"}""",
                DataSpan.Multi
            ),
            new(
                DataSource.PolarFlowNightlyRecoveryBlob,
                "polar/flow/nightly-recovery-blob.json",
                $$"""{"hrvData":[1,2],"startTime":"{{Day}}T22:00:00.000","samplingIntervalInMillis":5000,"samples":[1,2]}""",
                DataSpan.Multi
            ),
            new(
                DataSource.PolarFlowCalendarItems,
                "polar/flow/calendar-items.json",
                """{"exportVersion":"1.3","perceivedRecovery":[],"physicalInformations":[]}""",
                DataSpan.Multi
            ),
            new(
                DataSource.PolarFlowOrthostaticTest,
                "polar/flow/orthostatic.json",
                $$"""{"startTime":"{{Day}}T15:30:00.000","orthostaticTestResult":"OK","rrAvgSupine":1000,"rrMinStandup":720}""",
                DataSpan.Day,
                Noon
            ),
            new(
                DataSource.PolarFlowGenericPeriodTemperature,
                "polar/flow/period-temperature.json",
                $$"""{"meta":{"v":1},"id":"x","startTimeSeconds":{{EpochSeconds}},"restOfBytes":[],"type":7,"temperatureMeasurementSamples":[36.5]}""",
                DataSpan.Day,
                Midnight
            ),
            new(
                DataSource.PolarFlowGenericPeriodSkinContact,
                "polar/flow/period-skin-contact.json",
                $$"""{"meta":{"v":1},"id":"x","startTimeSeconds":{{EpochSeconds}},"restOfBytes":[],"type":8,"skinContactChanges":[1]}""",
                DataSpan.Day,
                Midnight
            ),
            new(
                DataSource.PolarFlowGenericPeriodEcg,
                "polar/flow/period-ecg.json",
                $$"""{"meta":{"v":1},"id":"x","startTimeSeconds":{{EpochSeconds}},"restOfBytes":[],"type":10,"rriMs":[800,810]}""",
                DataSpan.Day,
                Midnight
            ),
            new(
                DataSource.PolarFlowGenericPeriodSpo2,
                "polar/flow/period-spo2.json",
                $$"""{"meta":{"v":1},"id":"x","startTimeSeconds":{{EpochSeconds}},"restOfBytes":[],"type":11,"bloodOxygenPercent":[96]}""",
                DataSpan.Day,
                Midnight
            ),
        ];

    /// <summary>
    /// Every Fitbit export is a CSV identified by an exact header, so these are header plus one
    /// throwaway row. None of them reads a date column — the files span the whole account history
    /// — except the heart-rate one, which has its own case below.
    /// </summary>
    private static IEnumerable<CorpusCase> GoogleFitbit() =>
        [
            Fitbit(DataSource.GoogleFitbitActiveMinutes, "timestamp,light,moderate,very"),
            Fitbit(
                DataSource.GoogleFitbitActiveZoneMinutes,
                "timestamp,heart rate zone,total minutes"
            ),
            Fitbit(DataSource.GoogleFitbitActivityLevel, "timestamp,level"),
            Fitbit(DataSource.GoogleFitbitAltitude, "timestamp,gain"),
            Fitbit(DataSource.GoogleFitbitCalories, "timestamp,calories"),
            Fitbit(
                DataSource.GoogleFitbitCaloriesHeartrateZone,
                "timestamp,heart rate zone type,kcal"
            ),
            Fitbit(
                DataSource.GoogleFitbitDailyHeartrateVariability,
                "timestamp,average heart rate variability milliseconds,non rem heart rate beats per minute,entropy,deep sleep root mean square of successive differences milliseconds"
            ),
            Fitbit(
                DataSource.GoogleFitbitDailyOxygenSaturation,
                "timestamp,average percentage,lower bound percentage,upper bound percentage,baseline percentage,standard deviation percentage"
            ),
            Fitbit(DataSource.GoogleFitbitDemographicVo2Max, "timestamp,demographic vo2max"),
            Fitbit(DataSource.GoogleFitbitDistance, "timestamp,distance"),
            Fitbit(DataSource.GoogleFitbitFloors, "timestamp,floors"),
            Fitbit(
                DataSource.GoogleFitbitHeartrateNotification,
                "timestamp,heart rate notification type,heart rate threshold beats per minute,heart rate trigger value beats per minute"
            ),
            Fitbit(
                DataSource.GoogleFitbitHeartrateVariability,
                "timestamp,root mean square of successive differences milliseconds,standard deviation milliseconds"
            ),
            Fitbit(
                DataSource.GoogleFitbitLivePace,
                "timestamp,steps,distance millimeters,altitude gain millimeters"
            ),
            Fitbit(
                DataSource.GoogleFitbitOxygenSaturation,
                "timestamp,oxygen saturation percentage"
            ),
            Fitbit(DataSource.GoogleFitbitRespiratoryRate, "timestamp,breaths per minute"),
            Fitbit(
                DataSource.GoogleFitbitRespiratoryRateSleepSummary,
                "timestamp,deep sleep stats - milli breaths per minute,deep sleep stats - standard deviation milli breaths per minute,deep sleep stats - signal to noise,light sleep stats - milli breaths per minute,light sleep stats - standard deviation milli breaths per minute,light sleep stats - signal to noise,rem sleep stats - milli breaths per minute,rem sleep stats - standard deviation milli breaths per minute,rem sleep stats - signal to noise,full sleep stats - milli breaths per minute,full sleep stats - standard deviation milli breaths per minute,full sleep stats - signal to noise"
            ),
            Fitbit(DataSource.GoogleFitbitRunVo2Max, "timestamp,run VO2 max"),
            Fitbit(DataSource.GoogleFitbitSteps, "timestamp,steps"),
            Fitbit(
                DataSource.GoogleFitbitSwimLength,
                "timestamp,lap time,stroke count,stroke type"
            ),
            Fitbit(DataSource.GoogleFitbitWeight, "timestamp,weight grams"),
            Fitbit(
                DataSource.GoogleFitbitUserExercises,
                "exercise_id,exercise_start,exercise_end,utc_offset,exercise_created,exercise_last_updated,activity_name,log_type,pool_length,pool_length_unit,intervals,distance_units,tracker_total_calories,tracker_total_steps,tracker_total_distance_mm,tracker_total_altitude_mm,tracker_avg_heart_rate,tracker_peak_heart_rate,tracker_avg_pace_mm_per_second,tracker_avg_speed_mm_per_second,tracker_peak_speed_mm_per_second,tracker_auto_stride_run_mm,tracker_auto_stride_walk_mm,tracker_swim_lengths,tracker_pool_length,tracker_pool_length_unit,tracker_cardio_load,manually_logged_total_calories,manually_logged_total_steps,manually_logged_total_distance_mm,manually_logged_pool_length,manually_logged_pool_length_unit,events"
            ),
            Fitbit(
                DataSource.GoogleFitbitUserSleep,
                "sleep_id,sleep_type,minutes_in_sleep_period,minutes_after_wake_up,minutes_to_fall_asleep,minutes_asleep,minutes_awake,minutes_longest_awakening,minutes_to_persistent_sleep,start_utc_offset,sleep_start,end_utc_offset,sleep_end,data_source,sleep_created,sleep_last_updated"
            ),
            Fitbit(
                DataSource.GoogleFitbitUserSleepScore,
                "sleep_id,sleep_score_id,data_source,score_utc_offset,score_time,overall_score,duration_score,composition_score,revitalization_score,sleep_time_minutes,deep_sleep_minutes,rem_sleep_percent,resting_heart_rate,sleep_goal_minutes,waso_count_long_wakes,waso_count_all_wake_time,restlessness_normalized,hr_below_resting_hr,sleep_score_created,sleep_score_last_updated"
            ),
            Fitbit(
                DataSource.GoogleFitbitUserSleepStages,
                "sleep_id,sleep_stage_id,sleep_stage_type,start_utc_offset,sleep_stage_start,end_utc_offset,sleep_stage_end,data_source,sleep_stage_created,sleep_stage_last_updated"
            ),
            // Day rather than Multi, and with no timestamp: the header names no date column, so
            // the classifier claims the file without reading one.
            Fitbit(
                DataSource.GoogleFitbitGpsLocation,
                "timestamp,latitude,longitude,altitude",
                DataSpan.Day
            ),
            Fitbit(DataSource.GoogleFitbitSedentaryPeriod, "start time,end time", DataSpan.Day),
            // The one whose span comes off the path. A path without "daily" in it is a single day.
            new(
                DataSource.GoogleFitbitHeartrate,
                "fitbit/heart_rate-2014-10-27.csv",
                $"timestamp,beats per minute\n{Day}T15:30:00,112\n",
                DataSpan.Day,
                Noon
            ),
        ];

    private static CorpusCase Fitbit(
        DataSource source,
        string header,
        DataSpan span = DataSpan.Multi
    ) =>
        new(
            source,
            $"fitbit/{source}.csv",
            // A row of ones: no Fitbit classifier reads a cell, only the header.
            $"{header}\n{string.Join(',', Enumerable.Repeat("1", header.Split(',').Length))}\n",
            span
        );

    private static IEnumerable<CorpusCase> GoogleTimeline() =>
        [
            new(
                DataSource.GoogleTimeline,
                "takeout/location-history.json",
                """{"locations":[{"timestampMs":"1414368000000","latitudeE7":525000000,"longitudeE7":134000000}]}""",
                DataSpan.Multi
            ),
            new(
                DataSource.GoogleTimelineDevice,
                "takeout/timeline.json",
                $$"""{"semanticSegments":[{"startTime":"{{Day}}T15:30:00.000+01:00","endTime":"{{Day}}T16:00:00.000+01:00","timelinePath":[]}]}""",
                DataSpan.Multi
            ),
        ];

    private static IEnumerable<CorpusCase> Garmin() =>
        [
            new(
                DataSource.GarminSleepData,
                "garmin/sleep.json",
                $$"""{"sleepStartTimestampGMT":"{{Day}}T22:00:00.0","calendarDate":"{{Day}}","sleepEndTimestampGMT":"2014-10-28T06:00:00.0","sleepWindowConfirmationType":"ENHANCED_CONFIRMED","deepSleepSeconds":4200}""",
                DataSpan.Multi
            ),
            new(
                DataSource.GarminUdsFile,
                "garmin/uds.json",
                $$"""{"userProfilePK":1,"uuid":"abc","calendarDate":"{{Day}}","durationInMilliseconds":86400000,"totalKilocalories":2400}""",
                DataSpan.Multi
            ),
        ];

    /// <summary>
    /// The hand-curated collection: no timestamp in the file, so the date comes off the directory
    /// the file sat in.
    /// </summary>
    private static IEnumerable<CorpusCase> Collection() =>
        [
            new(
                DataSource.Gpx,
                "collection/2014.10.27 - 1530 - Autumn hike/track.gpx",
                """<?xml version="1.0" encoding="UTF-8"?><gpx version="1.1" creator="test"><trk><trkseg><trkpt lat="52.5" lon="13.4"><ele>45</ele></trkpt></trkseg></trk></gpx>""",
                DataSpan.Session,
                Noon
            ),
            new(
                DataSource.Kml,
                "collection/2014.10.27 - 1530 - Autumn hike/track.kml",
                """<?xml version="1.0" encoding="UTF-8"?><kml xmlns="http://www.opengis.net/kml/2.2"><Document><name>Autumn hike</name></Document></kml>""",
                DataSpan.Session,
                Noon
            ),
            new(
                DataSource.GpsiesCsv,
                "collection/2014.10.27 - 1530 - Autumn hike/track.csv",
                "Latitude,Longitude,Elevation\n52.5,13.4,45\n",
                DataSpan.Session,
                Noon
            ),
        ];

    private static IEnumerable<CorpusCase> RunGps() =>
        [
            new(
                DataSource.RunGpsCsvV1,
                "rungps/track.csv",
                "type;latitude;longitude;speed;heading;height;distance;timestamp;\n"
                    + $"T;52.5;13.4;3.1;180;45;1000;{Day}T15:30:00;\n",
                DataSpan.Session,
                Noon
            ),
            new(
                DataSource.RunGpsCsvV2,
                "rungps/track2.csv",
                "type;latitude;longitude;speed;heading;altitude;slope;ascentRate;distance;timestamp;heartRate;gpsDilution;temperature;cadence;\n"
                    + $"T;52.5;13.4;3.1;180;45;0.5;0.1;1000;{Day}T15:30:00;120;1.2;18;80;\n",
                DataSpan.Session,
                Noon
            ),
        ];

    private static IEnumerable<CorpusCase> Strava() =>
        [
            new(
                DataSource.StravaActivities,
                "strava/activities.csv",
                "Activity ID,Activity Date,Activity Name,Activity Type,Activity Description,Elapsed Time,Distance,Max Heart Rate,Relative Effort,Commute,Activity Private Note,Activity Gear,Filename,Athlete Weight,Bike Weight,Elapsed Time,Moving Time,Distance,Max Speed,Average Speed,Elevation Gain,Elevation Loss,Elevation Low,Elevation High,Max Grade,Average Grade,Average Positive Grade,Average Negative Grade,Max Cadence,Average Cadence,Max Heart Rate,Average Heart Rate,Max Watts,Average Watts,Calories,Max Temperature,Average Temperature,Relative Effort,Total Work,Number of Runs,Uphill Time,Downhill Time,Other Time,Perceived Exertion,Type,Start Time,Weighted Average Power,Power Count,Prefer Perceived Exertion,Perceived Relative Effort,Commute,Total Weight Lifted,From Upload,Grade Adjusted Distance,Weather Observation Time,Weather Condition,Weather Temperature,Apparent Temperature,Dewpoint,Humidity,Weather Pressure,Wind Speed,Wind Gust,Wind Bearing,Precipitation Intensity,Sunrise Time,Sunset Time,Moon Phase,Bike,Gear,Precipitation Probability,Precipitation Type,Cloud Cover,Weather Visibility,UV Index,Weather Ozone,Jump Count,Total Grit,Average Flow,Flagged,Average Elapsed Speed,Dirt Distance,Newly Explored Distance,Newly Explored Dirt Distance,Activity Count,Total Steps,Carbon Saved,Pool Length,Training Load,Intensity,Average Grade Adjusted Pace,Timer Time,Total Cycles,Recovery,With Pet,Competition,Long Run,For a Cause,Media\n"
                    + $"1234,{Day} 15:30:00,Autumn hike,Hike,,2530,8000\n",
                DataSpan.Multi
            ),
        ];

    private static IEnumerable<CorpusCase> TheFipsterApp() =>
        [
            new(
                DataSource.TheFipsterAppWeight,
                "thefipster/bodyweight/weights.json",
                $$"""[{"Weight":80.5,"Reason":"morning","Date":"{{Day}}T07:00:00"}]""",
                DataSpan.Multi
            ),
            new(
                DataSource.TheFipsterAppPlog,
                "thefipster/plog/plog.csv",
                $"pdate,ptime\n{Day},15:30\n",
                DataSpan.Multi
            ),
        ];

    private static IEnumerable<CorpusCase> Withings() =>
        [
            new(
                DataSource.WithingsBloodPressure,
                "withings/bp.csv",
                "Date,\"Heart rate\",Systolic,Diastolic,Comments\n"
                    + $"{Day} 15:30:00,62,118,74,\n",
                DataSpan.Multi
            ),
            new(
                DataSource.WithingsOther,
                "withings/other.csv",
                $"type,date,value\nweight,{Day} 07:00:00,80.5\n",
                DataSpan.Multi
            ),
            new(
                DataSource.WithingsSignal,
                "withings/signal.csv",
                "date,type,frequency,duration,wearposition,signal,doctor_assessment,doctor_name,checkup_date\n"
                    + $"{Day} 15:30:00,ecg,300,30,0,[1],,,\n",
                DataSpan.Multi
            ),
        ];
}
