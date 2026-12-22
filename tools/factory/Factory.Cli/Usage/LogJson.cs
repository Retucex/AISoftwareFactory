using System.Text.Json;

namespace Factory.Cli.Usage;

/// <summary>Reads fields of a log entry, taking a missing or odd one as empty: no tool documents its log format.</summary>
static class LogJson
{
    internal static string Str(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()! : "";

    internal static long Long(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number
            && v.TryGetInt64(out var n) ? n : 0;
}
