
using System.Text.Json;

namespace InternshipTracker.UI.Services;

public static class DataChangeEvents
{
    public static event Action<string, int>? DataChanged;

    public static void Publish(string entityType, int entityId)
    {
        if (string.IsNullOrWhiteSpace(entityType) || entityId <= 0)
            return;

        DataChanged?.Invoke(entityType, entityId);
    }

    public static bool TryRead(
        string message,
        out string entityType,
        out int entityId)
    {
        entityType = string.Empty;
        entityId = 0;

        try
        {
            using JsonDocument document = JsonDocument.Parse(message);

            JsonElement root = document.RootElement;

            if (!root.TryGetProperty("EventType", out var eventType) ||
                eventType.GetString() != "DATA_CHANGED")
                return false;

            if (!root.TryGetProperty("EntityType", out var entity) ||
                entity.ValueKind != JsonValueKind.String)
                return false;

            if (!root.TryGetProperty("EntityId", out var id) ||
                !id.TryGetInt32(out entityId) ||
                entityId <= 0)
                return false;

            entityType = entity.GetString() ?? string.Empty;

            return !string.IsNullOrWhiteSpace(entityType);
        }
        catch (JsonException)
        {
            return false;
        }
    }
}
