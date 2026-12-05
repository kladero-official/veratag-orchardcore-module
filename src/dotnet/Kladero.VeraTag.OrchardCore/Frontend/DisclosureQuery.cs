using System.Collections.Immutable;
using Kladero.VeraTag.OrchardCore.Core;
using Kladero.VeraTag.OrchardCore.Persistence;

namespace Kladero.VeraTag.OrchardCore.Frontend;

public sealed class DisclosureQuery(StateRepository repository)
{
    public async Task<DisclosureDelivery> LoadAsync(PageCandidates page, string acceptLanguage, string siteCulture, CancellationToken ct)
    {
        var state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
        var records = ImmutableArray.CreateBuilder<ContentRecord>();
        var renderers = ImmutableArray.CreateBuilder<RenderRequirement>();
        if (state.Snapshot is { } snapshot && state.Language.HasBeenSynced)
        {
            foreach (var item in snapshot.Pages.Where(row => PageMatcher.Matches(page, row.PageUrl)).SelectMany(row => row.Content))
            {
                if (item.ShouldBeDisclosed != true || string.IsNullOrWhiteSpace(item.ContentId) || string.IsNullOrWhiteSpace(item.ContentType) || string.IsNullOrWhiteSpace(item.ContentHtmlTag) || item.DisclosureType is not { Length: > 0 } disclosureType || string.IsNullOrWhiteSpace(disclosureType) || item.ConfigurationRef is not { } configRef || !snapshot.Configurations.TryGetValue(configRef, out var configuration)) continue;
                var languages = ResolveSlots(configuration, snapshot.TextTemplates);
                var selected = LanguageSelector.Choose(state.Language, acceptLanguage, siteCulture, languages);
                if (selected is not Result<string>.Success language || !languages.TryGetValue(language.Value, out var slots)) continue;
                var placements = ImmutableArray.CreateBuilder<ResolvedPlacement>();
                foreach (var reference in configuration.PlacementRefs)
                {
                    if (snapshot.Placements.TryGetValue(reference, out var placement) && PlacementResolver.Resolve(placement, slots) is Result<ResolvedPlacement>.Success resolved)
                    {
                        placements.Add(resolved.Value);
                        renderers.Add(placement.RenderScript);
                    }
                }
                if (placements.Count == 0) continue;
                var info = new DisclosureInformation(slots["disclosure_acronym"].Trim(), slots["disclosure_label"].Trim(), slots["disclosure_message"].Trim(), language.Value);
                records.Add(new ContentRecord(new ContentIdentification(item.ContentId, item.ContentType, item.ContentHtmlTag), new Disclosure(disclosureType, info, placements.ToImmutable())));
            }
        }
        return new DisclosureDelivery(new DisclosurePage(page.Site, page.Page, records.ToImmutable()), renderers.Distinct().ToImmutableArray());
    }

    private static ImmutableDictionary<string, ImmutableDictionary<string, string>> ResolveSlots(Configuration configuration, ImmutableDictionary<string, TextTemplate> templates)
    {
        var languages = new Dictionary<string, ImmutableDictionary<string, string>.Builder>(StringComparer.Ordinal);
        foreach (var slot in configuration.Slots)
        {
            foreach (var language in slot.Value)
            {
                var text = language.Value.Custom;
                if (text is null && language.Value.TemplateRef is { } reference && templates.TryGetValue(reference.Trim(), out var template)) text = template.Texts.GetValueOrDefault(language.Key);
                if (string.IsNullOrWhiteSpace(text)) continue;
                if (!languages.TryGetValue(language.Key, out var slots)) { slots = ImmutableDictionary.CreateBuilder<string, string>(StringComparer.Ordinal); languages.Add(language.Key, slots); }
                slots[slot.Key] = text;
            }
        }
        return languages.ToImmutableDictionary(pair => pair.Key, pair => pair.Value.ToImmutable(), StringComparer.Ordinal);
    }
}
