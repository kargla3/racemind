using System.Text.Json;
using System.Text.Json.Serialization;
using Google.Cloud.Firestore;
using RaceMind.Application.Activities;

namespace RaceMind.Infrastructure.Activities;

internal static class FirestoreActivitySerializer
{
    private static readonly JsonSerializerOptions s_jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static Dictionary<string, object> Serialize(Activity activity)
    {
        string json = JsonSerializer.Serialize(activity, s_jsonOptions);
        using JsonDocument document = JsonDocument.Parse(json);
        return (Dictionary<string, object>)ConvertToFirestoreValue(document.RootElement)!;
    }

    public static Activity Deserialize(IReadOnlyDictionary<string, object> document)
    {
        object jsonCompatibleDocument = ConvertToJsonValue(document)!;
        string json = JsonSerializer.Serialize(jsonCompatibleDocument, s_jsonOptions);
        return JsonSerializer.Deserialize<Activity>(json, s_jsonOptions)
            ?? throw new InvalidOperationException("The Firestore activity document is empty.");
    }

    private static object? ConvertToFirestoreValue(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.Object => element.EnumerateObject()
                .ToDictionary(property => property.Name, property => ConvertToFirestoreValue(property.Value)!),
            JsonValueKind.Array => element.EnumerateArray()
                .Select(ConvertToFirestoreValue)
                .Where(value => value is not null)
                .ToList(),
            JsonValueKind.String => ConvertStringToFirestoreValue(element.GetString()),
            JsonValueKind.Number when element.TryGetInt64(out long integer) => integer,
            JsonValueKind.Number => element.GetDouble(),
            JsonValueKind.True => true,
            JsonValueKind.False => false,
            _ => null
        };
    }

    private static object? ConvertStringToFirestoreValue(string? value)
    {
        if (value is not null
            && value.Contains('T', StringComparison.Ordinal)
            && DateTimeOffset.TryParse(
                value,
                null,
                System.Globalization.DateTimeStyles.RoundtripKind,
                out DateTimeOffset timestamp)
            && (value.EndsWith('Z')
                || (value.Length >= 6 && (value[^6] is '+' or '-'))))
        {
            return Timestamp.FromDateTimeOffset(timestamp);
        }

        return value;
    }

    private static object? ConvertToJsonValue(object? value)
    {
        return value switch
        {
            Timestamp timestamp => timestamp.ToDateTimeOffset(),
            IReadOnlyDictionary<string, object> map => map.ToDictionary(
                pair => pair.Key,
                pair => ConvertToJsonValue(pair.Value)),
            IDictionary<string, object> map => map.ToDictionary(
                pair => pair.Key,
                pair => ConvertToJsonValue(pair.Value)),
            IEnumerable<object> values => values.Select(ConvertToJsonValue).ToList(),
            _ => value
        };
    }
}
