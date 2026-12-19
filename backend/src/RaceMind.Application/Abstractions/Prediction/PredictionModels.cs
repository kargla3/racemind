namespace RaceMind.Application.Abstractions.Prediction;

public sealed record PredictionOptions
{
    public int DefaultWindowDays { get; init; } = 90;

    public double Exponent { get; init; } = 1.06;

    public double HalfLifeDays { get; init; } = 45;

    public int MaximumTargets { get; init; } = 8;
}

public sealed record PredictionActivityProjection(
    string ActivityKey,
    string SourceActivityId,
    DateTimeOffset? StartedAtUtc,
    DateTimeOffset? EndedAtUtc,
    double? DistanceMeters,
    double? ElapsedDurationSeconds,
    string? SportTypeKey,
    string? EventTypeKey,
    bool? IsManual,
    string? ParentSourceActivityId,
    bool? IsMultisportParent);

public sealed record PredictionCalculation(
    double PredictedDurationSeconds,
    double PredictedPaceSecondsPerKilometer);

public sealed record PredictionWarning(string Code, string Message);

public sealed record PredictionSourceResult(
    string ActivityId,
    double PredictedDurationSeconds,
    double NormalizedWeight);

public sealed record PredictionTargetResult(
    double TargetDistanceMeters,
    string Status,
    double? PredictedDurationSeconds,
    string? PredictedTimeFormatted,
    double? PredictedPaceSecondsPerKilometer,
    int ReferenceCount,
    DateTimeOffset? LatestReferenceAtUtc,
    IReadOnlyList<string> ReferenceActivityIds,
    double? CandidateRangeMinimumSeconds,
    double? CandidateRangeMaximumSeconds,
    IReadOnlyList<PredictionSourceResult> Sources,
    IReadOnlyList<PredictionWarning> Warnings);

public sealed record PredictionResponse(
    string Mode,
    string Status,
    string Interpretation,
    string ModelVersion,
    string ConfigurationVersion,
    DateTimeOffset CalculatedAtUtc,
    DateTimeOffset AsOfUtc,
    DateTimeOffset? WindowFromUtc,
    int? WindowDays,
    string? ReferenceActivityId,
    string? AsOfActivityId,
    int CandidatesScannedCount,
    int ReferencesUsedCount,
    IReadOnlyDictionary<string, int> RejectionSummary,
    IReadOnlyList<PredictionTargetResult> Results,
    double? SourceDistanceMeters = null,
    double? SourceElapsedDurationSeconds = null);

public sealed record PredictionHistoryPoint(
    DateTimeOffset AsOfUtc,
    string AsOfActivityId,
    double TargetDistanceMeters,
    string Status,
    double? PredictedDurationSeconds,
    string? PredictedTimeFormatted,
    double? PredictedPaceSecondsPerKilometer,
    int ReferenceCount,
    IReadOnlyList<PredictionWarning> Warnings);

public sealed record PredictionHistoryResponse(
    string Mode,
    string Status,
    int HistoryDays,
    int WindowDays,
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc,
    IReadOnlyList<PredictionHistoryPoint> Points);


