using System.Collections.Immutable;

namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record SlotText(string? TemplateRef, string? Custom)
{
    public JsonValue ToWireValue()
    {
        var fields = ImmutableDictionary<string, JsonValue>.Empty;
        if (TemplateRef is { } reference && Custom is null) return new JsonValue.Object(fields.Add("templateRef", new JsonValue.Text(reference)));
        if (Custom is { } custom && TemplateRef is null) return new JsonValue.Object(fields.Add("custom", new JsonValue.Text(custom)));
        throw WireDecoder.Invalid("Invalid stored disclosure slot.");
    }
}
