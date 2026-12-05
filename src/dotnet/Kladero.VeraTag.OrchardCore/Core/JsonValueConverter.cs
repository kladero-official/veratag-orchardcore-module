using System.Text.Json;
using System.Text.Json.Serialization;

namespace Kladero.VeraTag.OrchardCore.Core;

public sealed class JsonValueConverter : JsonConverter<JsonValue>
{
    public override bool HandleNull => true;

    public override JsonValue Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        using var document = JsonDocument.ParseValue(ref reader);
        return WireDecoder.DecodeTree(document.RootElement);
    }

    public override void Write(Utf8JsonWriter writer, JsonValue value, JsonSerializerOptions options)
    {
        switch (value)
        {
            case JsonValue.Null: writer.WriteNullValue(); break;
            case JsonValue.Boolean boolean: writer.WriteBooleanValue(boolean.Value); break;
            case JsonValue.Number number: writer.WriteNumberValue(number.Value); break;
            case JsonValue.Text text: writer.WriteStringValue(text.Value); break;
            case JsonValue.Array array:
                writer.WriteStartArray();
                foreach (var item in array.Values) Write(writer, item, options);
                writer.WriteEndArray();
                break;
            case JsonValue.Object obj:
                writer.WriteStartObject();
                foreach (var pair in obj.Values.OrderBy(pair => pair.Key, StringComparer.Ordinal))
                {
                    writer.WritePropertyName(pair.Key);
                    Write(writer, pair.Value, options);
                }
                writer.WriteEndObject();
                break;
            default: throw new JsonException("Unknown JSON value.");
        }
    }
}
