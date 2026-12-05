using System.Collections.Immutable;
using System.Globalization;
using Kladero.VeraTag.OrchardCore.Core;

namespace Kladero.VeraTag.OrchardCore.Frontend;

public static class LanguageSelector
{
    private static readonly string[] RequiredSlots = ["disclosure_acronym", "disclosure_label", "disclosure_message"];
    public static Result<string> Choose(LanguageSettings settings, string acceptLanguage, string siteCulture, ImmutableDictionary<string, ImmutableDictionary<string, string>> languages)
    {
        var fallback = Find(settings.FallbackLanguageBcp47, languages);
        if (fallback is null) return new Result<string>.Failure(new DomainError("unusable_fallback", "The disclosure fallback language is unavailable.", 422));
        IEnumerable<string> preferred = settings.PreferredMode == "server_preferred" ? [siteCulture] : ParseHeader(acceptLanguage);
        foreach (var candidate in preferred)
            if (Find(candidate, languages) is { } language) return new Result<string>.Success(language);
        return new Result<string>.Success(fallback);
    }

    private static string? Find(string requested, ImmutableDictionary<string, ImmutableDictionary<string, string>> languages)
    {
        if (string.IsNullOrWhiteSpace(requested)) return null;
        requested = requested.Trim();
        var normalized = Normalize(requested);
        var separator = requested.IndexOf('_', StringComparison.Ordinal);
        if (separator < 0) separator = requested.IndexOf('-', StringComparison.Ordinal);
        var exactBase = separator < 0 ? requested : requested[..separator];
        var basis = Normalize(exactBase);
        var keys = languages.Keys.Order(StringComparer.Ordinal).ToArray();
        var candidates = keys.Where(key => key == requested).Concat(keys.Where(key => Normalize(key) == normalized));
        if (basis != normalized)
            candidates = candidates.Concat(keys.Where(key => key == exactBase)).Concat(keys.Where(key => Normalize(key) == basis)).Concat(keys.Where(key => Normalize(key).StartsWith(basis + "-", StringComparison.Ordinal)));
        candidates = candidates.Distinct(StringComparer.Ordinal);
        foreach (var key in candidates)
            if (languages.TryGetValue(key, out var slots) && RequiredSlots.All(slot => slots.TryGetValue(slot, out var text) && !string.IsNullOrWhiteSpace(text))) return key;
        return null;
    }

    private static string Normalize(string language) => language.Trim().Replace('_', '-').ToLowerInvariant();

    private static IEnumerable<string> ParseHeader(string header)
    {
        var candidates = new List<(string Language, decimal Weight, int Order)>();
        var index = 0;
        foreach (var entry in header.Split(','))
        {
            var parts = entry.Split(';', StringSplitOptions.TrimEntries);
            var tag = parts[0];
            if (tag.Length == 0 || tag == "*" || tag.Any(ch => !char.IsAsciiLetterOrDigit(ch) && ch is not ('-' or '_'))) continue;
            var weight = 1m;
            var quality = parts.Skip(1).FirstOrDefault(part => part.StartsWith("q=", StringComparison.OrdinalIgnoreCase));
            if (quality is not null && !decimal.TryParse(quality[2..], NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out weight)) continue;
            if (weight is > 0 and <= 1) candidates.Add((tag.Replace('-', '_'), weight, index++));
        }
        return candidates.OrderByDescending(item => item.Weight).ThenBy(item => item.Order).Select(item => item.Language);
    }
}
