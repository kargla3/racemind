using System.Text.Json;

namespace RaceMind.Application.Activities;

internal static class ActivityJsonMapper
{
    public static Activity MapListItem(
        string sourceActivityId,
        JsonElement listItem,
        DateTimeOffset importedAt,
        string schemaVersion)
        => MapElement(sourceActivityId, listItem, importedAt, schemaVersion);

    public static Activity Map(
        string sourceActivityId,
        byte[] content,
        DateTimeOffset importedAt,
        string schemaVersion)
    {
        using JsonDocument document = JsonDocument.Parse(content);
        return MapElement(sourceActivityId, document.RootElement, importedAt, schemaVersion);
    }

    private static Activity MapElement(
        string sourceActivityId,
        JsonElement root,
        DateTimeOffset importedAt,
        string schemaVersion)
    {
        JsonElement summary = GetObject(root, "summaryDTO");
        JsonElement source = summary.ValueKind == JsonValueKind.Object ? summary : root;
        JsonElement activityType = GetObject(root, "activityType");
        JsonElement eventType = GetObject(root, "eventTypeDTO");
        JsonElement metadata = GetObject(root, "metadataDTO");
        JsonElement timezone = GetObject(root, "timeZoneUnitDTO");
        if (activityType.ValueKind != JsonValueKind.Object)
        {
            activityType = GetObject(root, "activityTypeDTO");
        }

        return new Activity
        {
            SchemaVersion = schemaVersion,
            Provider = "Garmin",
            SourceActivityId = sourceActivityId,
            SourceActivityUuid = GetString(root, "activityUUID")
                ?? GetString(GetObject(root, "activityUUID"), "uuid"),
            SourceUserId = GetString(root, "userId") ?? GetString(root, "userProfileId"),
            Name = GetString(root, "activityName"),
            Description = GetString(root, "description"),
            Sport = new ActivitySport(
                GetString(activityType, "typeId") ?? GetString(root, "activityTypeId"),
                GetString(activityType, "typeKey") ?? GetString(root, "activityTypeKey"),
                GetString(activityType, "parentTypeId") ?? GetString(root, "parentActivityTypeId")),
            Event = new ActivityEvent(GetString(eventType, "typeKey") ?? GetString(root, "eventTypeKey")),
            Relationship = new ActivityRelationship(
                GetString(root, "parentActivityId"),
                GetBool(root, "isMultiSportParent") ?? GetBool(metadata, "isMultiSportParent")),
            Flags = new ActivityFlags(
                GetBool(metadata, "manualActivity"),
                GetBool(metadata, "favorite"),
                GetBool(metadata, "personalRecord"),
                GetBool(metadata, "isOriginal"),
                GetBool(metadata, "trimmed"),
                GetBool(metadata, "elevationCorrected")),
            Time = new ActivityTime
            {
                StartedAtUtc = GetDateTimeOffset(root, "startTimeGMT"),
                EndedAtUtc = GetDateTimeOffset(root, "endTimeGMT"),
                StartLocalText = GetString(root, "startTimeLocal"),
                LocalDate = GetString(root, "beginTimestamp"),
                TimeZoneId = GetString(timezone, "timeZone"),
                TimerDurationSeconds = GetDouble(source, "duration"),
                ElapsedDurationSeconds = GetDouble(source, "elapsedDuration"),
                MovingDurationSeconds = GetDouble(source, "movingDuration")
            },
            DistanceMeters = GetDouble(source, "distance"),
            Speed = new ActivitySpeed(
                GetDouble(source, "averageSpeed"),
                GetDouble(source, "averageMovingSpeed"),
                GetDouble(source, "maxSpeed"),
                GetDouble(source, "averageGradeAdjustedSpeed")),
            Elevation = new ActivityElevation(
                GetDouble(source, "elevationGain"),
                GetDouble(source, "elevationLoss"),
                GetDouble(source, "minElevation"),
                GetDouble(source, "maxElevation"),
                GetDouble(source, "avgElevation")),
            Location = new ActivityLocation(
                GetString(root, "locationName"),
                GetGeoPoint(source, "startLatitude", "startLongitude"),
                GetGeoPoint(source, "endLatitude", "endLongitude")),
            HeartRate = new ActivityHeartRate
            {
                AverageBpm = GetDouble(source, "averageHR"),
                MinBpm = GetDouble(source, "minHR"),
                MaxBpm = GetDouble(source, "maxHR")
            },
            Running = new ActivityRunning
            {
                AverageCadenceStepsPerMinute = GetDouble(source, "averageRunCadence"),
                MaxCadenceStepsPerMinute = GetDouble(source, "maxRunCadence"),
                Steps = GetLong(source, "steps"),
                AverageStrideLengthMeters = GetDouble(source, "strideLength") / 100,
                AverageVerticalOscillationMeters = GetDouble(source, "avgVerticalOscillation") / 100
            },
            Power = new ActivityPower
            {
                AverageWatts = GetDouble(source, "averagePower"),
                MinWatts = GetDouble(source, "minPower"),
                MaxWatts = GetDouble(source, "maxPower")
            },
            Energy = new ActivityEnergy(
                GetDouble(source, "calories"),
                GetDouble(source, "bmrCalories")),
            Hydration = new ActivityHydration(
                GetDouble(source, "waterEstimated"),
                GetDouble(source, "waterConsumed")),
            Intensity = new ActivityIntensity(
                GetDouble(source, "moderateIntensityMinutes"),
                GetDouble(source, "vigorousIntensityMinutes")),
            BodyBattery = new ActivityBodyBattery(GetDouble(source, "differenceBodyBattery")),
            Device = new ActivityDevice(
                GetString(metadata, "manufacturer") ?? GetString(root, "manufacturer"),
                GetLong(metadata, "lapCount") ?? GetLong(source, "lapCount")),
            Import = new ActivityImportMetadata
            {
                FirstImportedAtUtc = importedAt,
                LastImportedAtUtc = importedAt,
                SourceUpdatedAtUtc = GetDateTimeOffset(metadata, "lastUpdateDate"),
                MappingVersion = schemaVersion,
                DetailStatus = ActivityResourceStatus.NotFetched,
                WorkoutsStatus = ActivityResourceStatus.NotFetched,
                OriginalFileStatus = ActivityResourceStatus.NotFetched
            }
        };
    }

    private static JsonElement GetObject(JsonElement element, string propertyName)
        => element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(propertyName, out JsonElement value) ? value : default;

    private static ActivityGeoPoint? GetGeoPoint(JsonElement element, string latitudeName, string longitudeName)
    {
        double? latitude = GetDouble(element, latitudeName);
        double? longitude = GetDouble(element, longitudeName);
        return latitude is double latitudeValue && longitude is double longitudeValue
            ? new ActivityGeoPoint(latitudeValue, longitudeValue)
            : null;
    }

    private static string? GetString(JsonElement element, string propertyName)
        => element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(propertyName, out JsonElement value)
            ? value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : value.ValueKind == JsonValueKind.Number ? value.GetRawText() : null
            : null;

    private static bool? GetBool(JsonElement element, string propertyName)
        => element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(propertyName, out JsonElement value)
            ? value.ValueKind is JsonValueKind.True or JsonValueKind.False ? value.GetBoolean() : null
            : null;

    private static double? GetDouble(JsonElement element, string propertyName)
        => element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(propertyName, out JsonElement value)
            && value.ValueKind == JsonValueKind.Number
            && value.TryGetDouble(out double result) ? result : null;

    private static long? GetLong(JsonElement element, string propertyName)
        => element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(propertyName, out JsonElement value)
            && value.ValueKind == JsonValueKind.Number
            && value.TryGetInt64(out long result) ? result : null;

    private static DateTimeOffset? GetDateTimeOffset(JsonElement element, string propertyName)
    {
        string? value = GetString(element, propertyName);
        return DateTimeOffset.TryParse(
            value,
            null,
            System.Globalization.DateTimeStyles.AssumeUniversal,
            out DateTimeOffset result)
            ? result.ToUniversalTime()
            : null;
    }
}
