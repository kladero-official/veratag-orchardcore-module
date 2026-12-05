using System.Collections.Immutable;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Kladero.VeraTag.OrchardCore.Core;

public static partial class WireDecoder
{
    private static readonly ImmutableHashSet<string> Languages = ["bg", "hr", "cs", "da", "nl", "en", "et", "fi", "fr", "de", "el", "hu", "ga", "it", "lv", "lt", "mt", "pl", "pt", "ro", "sk", "sl", "es", "sv"];

    public static DomainException Invalid(string message) => new(new DomainError("invalid_payload", message, 400));

    public static Result<T> Decode<T>(ReadOnlyMemory<byte> bytes, Func<JsonValue, T> decoder)
    {
        try
        {
            using var document = JsonDocument.Parse(bytes, new JsonDocumentOptions { MaxDepth = 64 });
            return new Result<T>.Success(decoder(DecodeTree(document.RootElement)));
        }
        catch (JsonException)
        {
            return new Result<T>.Failure(new DomainError("invalid_payload", "Invalid JSON response.", 400));
        }
        catch (DomainException error)
        {
            return new Result<T>.Failure(error.Error);
        }
    }

    public static T Require<T>(Result<T> result) => result switch
    {
        Result<T>.Success success => success.Value,
        Result<T>.Failure failure => throw new DomainException(failure.Error),
        _ => throw new InvalidOperationException("Unknown result."),
    };

    public static JsonValue DecodeTree(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.Null => new JsonValue.Null(),
        JsonValueKind.True => new JsonValue.Boolean(true),
        JsonValueKind.False => new JsonValue.Boolean(false),
        JsonValueKind.String => new JsonValue.Text(value.GetString() ?? throw Invalid("Invalid string.")),
        JsonValueKind.Number when value.TryGetDecimal(out var number) => new JsonValue.Number(number),
        JsonValueKind.Array => new JsonValue.Array(value.EnumerateArray().Select(DecodeTree).ToImmutableArray()),
        JsonValueKind.Object => ReadObject(value),
        _ => throw Invalid("Invalid JSON value."),
    };

    private static JsonValue.Object ReadObject(JsonElement value)
    {
        var builder = ImmutableDictionary.CreateBuilder<string, JsonValue>(StringComparer.Ordinal);
        foreach (var property in value.EnumerateObject())
        {
            if (!builder.TryAdd(property.Name, DecodeTree(property.Value))) throw Invalid("Duplicate JSON property.");
        }
        return new JsonValue.Object(builder.ToImmutable());
    }

    public static JsonValue.Object Object(JsonValue value) => value is JsonValue.Object obj ? obj : throw Invalid("Expected an object.");
    public static JsonValue Field(JsonValue value, string name) => Object(value).Values.TryGetValue(name, out var item) ? item : throw Invalid($"Missing required {name}.");
    public static JsonValue? Optional(JsonValue value, string name) => Object(value).Values.GetValueOrDefault(name);
    public static string Text(JsonValue value) => value is JsonValue.Text text ? text.Value : throw Invalid("Expected a string.");
    public static string Nonblank(JsonValue value, string name)
    {
        var text = Text(Field(value, name)).Trim();
        return text.Length > 0 ? text : throw Invalid($"Missing required {name}.");
    }
    public static bool Boolean(JsonValue value) => value is JsonValue.Boolean boolean ? boolean.Value : throw Invalid("Expected a boolean.");
    public static long Integer(JsonValue value) => value is JsonValue.Number number && decimal.Truncate(number.Value) == number.Value && number.Value >= long.MinValue && number.Value <= long.MaxValue ? decimal.ToInt64(number.Value) : throw Invalid("Expected an integer.");
    public static ImmutableArray<T> Array<T>(JsonValue value, Func<JsonValue, T> decode) => value is JsonValue.Array array ? array.Values.Select(decode).ToImmutableArray() : throw Invalid("Expected an array.");
    public static ImmutableDictionary<string, T> Map<T>(JsonValue value, Func<JsonValue, T> decode) => Object(value).Values.ToImmutableDictionary(pair => pair.Key, pair => decode(pair.Value), StringComparer.Ordinal);
    public static string Path(JsonValue value)
    {
        var path = Text(value);
        if (!path.StartsWith('/') || path.StartsWith("//", StringComparison.Ordinal) || path.Contains('\\', StringComparison.Ordinal) || path.Any(char.IsControl) || Uri.TryCreate(path, UriKind.Absolute, out var absolute) && absolute.Scheme != "file") throw Invalid("Invalid dashboard path.");
        return path;
    }
    public static bool IsLanguage(string value) => Languages.Contains(value);
    public static LanguageSettings DecodeLanguage(JsonValue value)
    {
        var mode = Text(Field(value, "preferredMode"));
        var fallback = Text(Field(value, "fallbackLanguageBcp47"));
        if (mode is not ("visitor_preferred" or "server_preferred") || !IsLanguage(fallback)) throw Invalid("Invalid disclosure language settings.");
        return new LanguageSettings(mode, fallback, true);
    }
    public static Result<PullSnapshot> DecodeSnapshot(ReadOnlyMemory<byte> json) => Decode(json, DecodePullSnapshot);
    public static Result<PushInstruction> DecodePush(ReadOnlyMemory<byte> json) => Decode(json, value =>
    {
        if (value is not JsonValue.Object obj || obj.Values.GetValueOrDefault("instruction") is not JsonValue.Text instruction || obj.Values.GetValueOrDefault("data") is not JsonValue.Object data)
            throw new DomainException(new DomainError("veratag_push_api_invalid_payload", "Push payload must contain string instruction and object data.", 400));
        var name = instruction.Value.Trim();
        if (name.Length == 0) throw new DomainException(new DomainError("veratag_push_api_invalid_instruction", "Push instruction is required.", 400));
        return new PushInstruction(name, data);
    });
    public static Result<SettingsUpdate> DecodeSettingsUpdate(ReadOnlyMemory<byte> json) => Decode(json, value => new SettingsUpdate(Optional(value, "apiKey") is { } key ? Text(key).Trim() : null));
    public static SlotText DecodeSlotText(JsonValue value)
    {
        var fields = Object(value).Values;
        if (fields.Count != 1) throw Invalid("Invalid slot text.");
        if (fields.TryGetValue("templateRef", out var reference)) return new SlotText(Text(reference), null);
        if (fields.TryGetValue("custom", out var custom)) return new SlotText(null, Text(custom));
        throw Invalid("Invalid slot text.");
    }
    public static ChannelDetails DecodeChannelDetails(JsonValue value)
    {
        var mode = Text(Field(value, "visitorPreferredDisclosureLanguageMode"));
        var fallback = Text(Field(value, "visitorFallbackDisclosureLanguageBcp47"));
        if (mode is not ("visitor_preferred" or "server_preferred") || !IsLanguage(fallback)) throw Invalid("Invalid channel language settings.");
        var name = Field(value, "displayName");
        var push = Field(value, "pushApiStatus");
        return new ChannelDetails(name is JsonValue.Null ? null : Text(name), DecodeChannelPaths(Field(value, "paths")), mode, fallback, push is JsonValue.Null ? null : DecodeEmbeddedPush(push));
    }
    public static RenderRequirement DecodeRenderRequirement(JsonValue value)
    {
        var name = Nonblank(value, "fileName");
        var version = Nonblank(value, "scriptReleaseVersion");
        if (!SafeRendererName().IsMatch(name) || !SafeVersion().IsMatch(version) || name.Split('.').Any(part => part.StartsWith("php", StringComparison.OrdinalIgnoreCase) || new[] { "asp", "aspx", "cgi", "phtml", "phar", "pl", "py", "shtml" }.Contains(part, StringComparer.OrdinalIgnoreCase))) throw Invalid("Unsafe renderer filename or version.");
        return new RenderRequirement(name, version);
    }
    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9_-]*(?:[.-][A-Za-z0-9_-]+)*[.]js$", RegexOptions.CultureInvariant)]
    private static partial Regex SafeRendererName();
    [GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9_-]*(?:[.][A-Za-z0-9_-]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex SafeVersion();

    public static Issue DecodeIssue(JsonValue value)
    {
        var impact = Nonblank(value, "impact");
        if (impact is not ("action_required" or "action_recommended")) throw Invalid("Invalid disclosure issue impact.");
        return new Issue(Optional(value, "id") is { } id && id is not JsonValue.Null ? Integer(id) : null,
            Nonblank(value, "reason"), impact, Nonblank(value, "message"),
            Optional(value, "detectedAt") is { } detected && detected is not JsonValue.Null ? Text(detected) : null);
    }

    public static ChannelPaths DecodeChannelPaths(JsonValue value) => new(
        Path(Field(value, "channelDashboardPath")),
        Path(Field(value, "channelDisclosureConfigurationsPath")),
        Path(Field(value, "channelDisclosureTextTemplatesPath")),
        Path(Field(value, "channelDisclosurePlacementsPath")),
        Path(Field(value, "channelContentManagementPath")),
        Path(Field(value, "channelSettingsPath")));

    public static EmbeddedPush DecodeEmbeddedPush(JsonValue value) => new(
        Boolean(Field(value, "configured")),
        Boolean(Field(value, "enabled")),
        Boolean(Field(value, "hasSecret")),
        Field(value, "secretStub") is JsonValue.Null ? null : Text(Field(value, "secretStub")),
        Field(value, "lastPushAttemptAt") is JsonValue.Null ? null : Text(Field(value, "lastPushAttemptAt")),
        Field(value, "lastPushAttemptStatus") is JsonValue.Null ? null : Text(Field(value, "lastPushAttemptStatus")),
        Field(value, "lastPushAttemptStatusMessage") is JsonValue.Null ? null : Text(Field(value, "lastPushAttemptStatusMessage")),
        Field(value, "lastSuccessfulPushAt") is JsonValue.Null ? null : Text(Field(value, "lastSuccessfulPushAt")),
        Field(value, "lastSuccessfulPushMessage") is JsonValue.Null ? null : Text(Field(value, "lastSuccessfulPushMessage")));

    public static Configuration DecodeConfiguration(JsonValue value) => new(
        Text(Field(value, "name")),
        Array(Field(value, "issues"), item => DecodeIssue(item)),
        Array(Field(value, "placementRefs"), item => Text(item)),
        Map(Field(value, "slots"), value66 => Map(value66, value37 => DecodeSlotText(value37))));

    public static PlacementSchema DecodePlacementSchema(JsonValue value) => new(
        Text(Field(value, "schemaName")),
        Text(Field(value, "schemaVersion")));

    public static Placement DecodePlacement(JsonValue value) => new(
        Text(Field(value, "name")),
        Array(Field(value, "issues"), item => DecodeIssue(item)),
        DecodePlacementSchema(Field(value, "schema")),
        DecodeRenderRequirement(Field(value, "renderScript")),
        Field(value, "rawParams"),
        Map(Field(value, "slotBindings"), value35 => Text(value35)));

    public static TextTemplate DecodeTextTemplate(JsonValue value) => new(
        Text(Field(value, "name")),
        Array(Field(value, "issues"), item => DecodeIssue(item)),
        Map(Field(value, "texts"), value35 => Text(value35)));

    public static ContentItem DecodeContentItem(JsonValue value) => new(
        Text(Field(value, "contentId")).Trim(),
        Text(Field(value, "contentType")).Trim(),
        Text(Field(value, "contentHtmlTag")).Trim(),
        Field(value, "contentDisplay"),
        NullableTrimmedText(Field(value, "disclosureType")),
        NullableTrimmedText(Field(value, "configurationRef")),
        Field(value, "shouldBeDisclosed") is JsonValue.Null ? null : Boolean(Field(value, "shouldBeDisclosed")),
        Array(Field(value, "issues"), item => DecodeIssue(item)));

    private static string? NullableTrimmedText(JsonValue value)
    {
        if (value is JsonValue.Null) return null;
        var text = Text(value).Trim();
        return text.Length == 0 ? null : text;
    }

    public static ContentPage DecodeContentPage(JsonValue value) => new(
        Nonblank(value, "pageUrl"),
        Array(Field(value, "content"), item => DecodeContentItem(item)));

    public static PullSnapshot DecodePullSnapshot(JsonValue value) => new(
        DecodeChannelDetails(Field(value, "channelDetails")),
        Map(Field(value, "configurations"), value42 => DecodeConfiguration(value42)),
        Map(Field(value, "placements"), value38 => DecodePlacement(value38)),
        Map(Field(value, "textTemplates"), value41 => DecodeTextTemplate(value41)),
        Array(Field(value, "pages"), item => DecodeContentPage(item)));

    public static PushStatus DecodePushStatus(JsonValue value) => new(
        Boolean(Field(value, "configured")),
        Boolean(Field(value, "enabled")),
        Field(value, "endpointUrl") is JsonValue.Null ? null : Text(Field(value, "endpointUrl")),
        Boolean(Field(value, "hasCredential")),
        Field(value, "secretStub") is JsonValue.Null ? null : Text(Field(value, "secretStub")),
        Field(value, "lastPushAttemptAt") is JsonValue.Null ? null : Text(Field(value, "lastPushAttemptAt")),
        Field(value, "lastPushAttemptStatus") is JsonValue.Null ? null : Text(Field(value, "lastPushAttemptStatus")),
        Field(value, "lastPushAttemptStatusMessage") is JsonValue.Null ? null : Text(Field(value, "lastPushAttemptStatusMessage")),
        Field(value, "lastSuccessfulPushAt") is JsonValue.Null ? null : Text(Field(value, "lastSuccessfulPushAt")),
        Field(value, "lastSuccessfulPushMessage") is JsonValue.Null ? null : Text(Field(value, "lastSuccessfulPushMessage")),
        Text(Field(value, "receivingUrl")));
}
