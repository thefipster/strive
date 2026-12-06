namespace Fip.Strive.Application.Features.Classification.Models;

/// <summary>
/// A recognised (vendor, data type) pair — what a classifier claims a file is. The numeric values
/// are the legacy prototype's verbatim, grouped by vendor in thousands, because classification
/// results carry the member's <em>name</em> into the database and comparing a new run against the
/// prototype's output only means anything while the two sets line up.
/// </summary>
/// <remarks>
/// Stored as the name, never the ordinal, so inserting a member cannot reinterpret existing rows.
/// </remarks>
public enum DataSource
{
    /// <summary>No classifier claimed the file. Never stored — the absence of a match is recorded
    /// as <see cref="ClassificationConfidence.Unknown"/> on the entry instead.</summary>
    None = 0,

    PolarProTrainerHrm = 1001,
    PolarProTrainerPdd = 1002,

    RunGpsCsvV1 = 2001,
    RunGpsCsvV2 = 2002,

    GpsiesCsv = 3000,

    Kml = 4000,
    Gpx = 4001,

    PolarFlowActivity = 5001,
    PolarFlow247Ohr = 5002,
    PolarFlowGenericPeriodTemperature = 5003,
    PolarFlowPpi = 5004,
    PolarFlowTarget = 5005,
    PolarFlowTraining = 5006,
    PolarFlowSleepResult = 5007,
    PolarFlowSleepScore = 5008,
    PolarFlowCalendarItems = 5009,
    PolarFlowGenericPeriodSpo2 = 5010,
    PolarFlowGenericPeriodSkinContact = 5011,
    PolarFlowGenericPeriodEcg = 5012,
    PolarFlowOrthostaticTest = 5013,
    PolarFlowSleepWake = 5014,
    PolarFlowNightlyRecovery = 5015,
    PolarFlowNightlyRecoveryBlob = 5016,

    GoogleFitbitActiveMinutes = 6001,
    GoogleFitbitActiveZoneMinutes = 6002,
    GoogleFitbitActivityLevel = 6003,
    GoogleFitbitAltitude = 6004,
    GoogleFitbitCalories = 6005,
    GoogleFitbitDailyHeartrateVariability = 6006,
    GoogleFitbitDailyOxygenSaturation = 6007,
    GoogleFitbitDemographicVo2Max = 6008,
    GoogleFitbitDistance = 6009,
    GoogleFitbitFloors = 6010,
    GoogleFitbitGpsLocation = 6011,
    GoogleFitbitHeartrate = 6012,
    GoogleFitbitHeartrateNotification = 6013,
    GoogleFitbitHeartrateVariability = 6014,
    GoogleFitbitLivePace = 6015,
    GoogleFitbitOxygenSaturation = 6016,
    GoogleFitbitRespiratoryRate = 6017,
    GoogleFitbitRespiratoryRateSleepSummary = 6018,
    GoogleFitbitRunVo2Max = 6019,
    GoogleFitbitSedentaryPeriod = 6020,
    GoogleFitbitSteps = 6021,
    GoogleFitbitSwimLength = 6022,
    GoogleFitbitUserExercises = 6023,
    GoogleFitbitUserSleep = 6024,
    GoogleFitbitUserSleepScore = 6025,
    GoogleFitbitUserSleepStages = 6026,
    GoogleFitbitWeight = 6027,
    GoogleFitbitCaloriesHeartrateZone = 6028,

    TheFipsterAppWeight = 7001,
    TheFipsterAppPlog = 7002,

    WithingsBloodPressure = 8001,
    WithingsOther = 8002,
    WithingsSignal = 8003,

    StravaActivities = 9001,

    GarminSleepData = 10001,
    GarminUdsFile = 10002,

    GoogleTimeline = 11001,
    GoogleTimelineDevice = 11002,
}
