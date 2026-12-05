using System.Text.Json;

namespace Kladero.VeraTag.OrchardCore.Core;

public static class WireJson
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        MaxDepth = 64,
        PropertyNameCaseInsensitive = false,
    };

    public static byte[] Encode<T>(T typedValue) => JsonSerializer.SerializeToUtf8Bytes(typedValue, Options);
    public static string Text<T>(T typedValue) => JsonSerializer.Serialize(typedValue, Options);
}
