using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Kladero.VeraTag.OrchardCore.Core;

[JsonConverter(typeof(JsonValueConverter))]
public abstract record JsonValue
{
    private JsonValue() { }
    public sealed record Null : JsonValue;
    public sealed record Boolean(bool Value) : JsonValue;
    public sealed record Number(decimal Value) : JsonValue;
    public sealed record Text(string Value) : JsonValue;
    public sealed record Array(ImmutableArray<JsonValue> Values) : JsonValue;
    public sealed record Object(ImmutableDictionary<string, JsonValue> Values) : JsonValue;
}
