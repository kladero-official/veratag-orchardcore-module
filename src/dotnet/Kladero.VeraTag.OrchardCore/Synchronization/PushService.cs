using System.Collections.Immutable;
using Kladero.VeraTag.OrchardCore.Core;
using Kladero.VeraTag.OrchardCore.Persistence;

namespace Kladero.VeraTag.OrchardCore.Synchronization;

public sealed class PushService(StateRepository repository, TimeProvider time, ResetService reset)
{
    public static string? Reference(PushInstruction instruction)
    {
        foreach (var key in new[] { "configurationRef", "placementRef", "textTemplateRef", "contentId", "channelPublicId" })
            if (instruction.Data.Values.GetValueOrDefault(key) is JsonValue.Text text && text.Value.Trim().Length > 0) return text.Value.Trim();
        if (instruction.Instruction == "WEB_CONTENT_UPSERT" && instruction.Data.Values.GetValueOrDefault("content") is JsonValue.Object item && item.Values.GetValueOrDefault("contentId") is JsonValue.Text id) return id.Value.Trim();
        return null;
    }

    public TenantState Log(TenantState state, PushInstruction instruction, bool ok, string? message)
    {
        var next = state.History.IsEmpty ? 1 : checked(state.History.Max(row => row.Id) + 1);
        var receivedAt = PullService.Utc(time.GetUtcNow());
        return state with { LastPushReceivedAt = receivedAt, History = state.History.Add(new PushLog(next, receivedAt, instruction.Instruction, Reference(instruction), ok, message)) };
    }

    public async Task<PushApplied> ApplyAsync(TenantState state, PushInstruction instruction, CancellationToken ct)
    {
        if (instruction.Instruction == "CHANNEL_DELETE")
        {
            state = await reset.ResetLocalAsync(state, ct).ConfigureAwait(false);
            await repository.CommitAsync(Log(state, instruction, true, null), ct).ConfigureAwait(false);
            return new PushApplied(instruction.Instruction, Reference(instruction));
        }
        var snapshot = state.Snapshot ?? PullSnapshot.Empty();
        var data = instruction.Data;
        var old = snapshot;
        string? changedPage = null;
        string? changedContent = null;
        var changedConfigurations = new HashSet<string>(StringComparer.Ordinal);
        var changedPlacements = new HashSet<string>(StringComparer.Ordinal);
        var changedTemplates = new HashSet<string>(StringComparer.Ordinal);
        switch (instruction.Instruction)
        {
            case "WEB_CONTENT_UPSERT":
                {
                    var page = WireDecoder.Nonblank(data, "pageUrl");
                    var item = WireDecoder.DecodeContentItem(WireDecoder.Field(data, "content"));
                    if (item.ContentId.Trim().Length == 0) throw WireDecoder.Invalid("WEB_CONTENT_UPSERT contentId is required.");
                    snapshot = Bundled(snapshot, data, changedConfigurations, changedPlacements, changedTemplates);
                    changedPage = page;
                    changedContent = item.ContentId;
                    snapshot = snapshot with { Pages = UpsertPage(snapshot.Pages, page, item) };
                    break;
                }
            case "WEB_CONTENT_DELETE":
                {
                    var page = WireDecoder.Nonblank(data, "pageUrl");
                    var id = WireDecoder.Nonblank(data, "contentId");
                    snapshot = snapshot with { Pages = snapshot.Pages.Select(row => row.PageUrl == page ? row with { Content = row.Content.Where(item => item.ContentId != id).ToImmutableArray() } : row).Where(row => row.PageUrl != page || !row.Content.IsEmpty).ToImmutableArray() };
                    break;
                }
            case "WEB_CONFIGURATION_UPSERT":
                {
                    var reference = WireDecoder.Nonblank(data, "configurationRef");
                    var configuration = WireDecoder.DecodeConfiguration(WireDecoder.Field(data, "configuration"));
                    snapshot = Bundled(snapshot, data, changedConfigurations, changedPlacements, changedTemplates);
                    changedConfigurations.Add(reference);
                    snapshot = snapshot with { Configurations = snapshot.Configurations.SetItem(reference, configuration) };
                    break;
                }
            case "WEB_CONFIGURATION_DELETE":
                snapshot = snapshot with { Configurations = snapshot.Configurations.Remove(WireDecoder.Nonblank(data, "configurationRef")) };
                break;
            case "WEB_PLACEMENT_UPSERT":
                {
                    var reference = WireDecoder.Nonblank(data, "placementRef");
                    changedPlacements.Add(reference);
                    snapshot = snapshot with { Placements = snapshot.Placements.SetItem(reference, WireDecoder.DecodePlacement(WireDecoder.Field(data, "placement"))) };
                    break;
                }
            case "WEB_PLACEMENT_DELETE":
                snapshot = snapshot with { Placements = snapshot.Placements.Remove(WireDecoder.Nonblank(data, "placementRef")) };
                break;
            case "WEB_TEXT_TEMPLATE_UPSERT":
                {
                    var reference = WireDecoder.Nonblank(data, "textTemplateRef");
                    changedTemplates.Add(reference);
                    snapshot = snapshot with { TextTemplates = snapshot.TextTemplates.SetItem(reference, WireDecoder.DecodeTextTemplate(WireDecoder.Field(data, "textTemplate"))) };
                    break;
                }
            case "WEB_TEXT_TEMPLATE_DELETE":
                snapshot = snapshot with { TextTemplates = snapshot.TextTemplates.Remove(WireDecoder.Nonblank(data, "textTemplateRef")) };
                break;
            case "CHANNEL_UPSERT":
                {
                    var details = snapshot.ChannelDetails;
                    var name = WireDecoder.Optional(data, "displayName") is { } display ? WireDecoder.Text(display).Trim() : "";
                    var mode = WireDecoder.Optional(data, "visitorPreferredDisclosureLanguageMode");
                    var fallback = WireDecoder.Optional(data, "visitorFallbackDisclosureLanguageBcp47");
                    if (mode is not null && fallback is not null)
                    {
                        var languageMode = WireDecoder.Text(mode).Trim();
                        var languageFallback = WireDecoder.Text(fallback).Trim();
                        if (languageMode.Length > 0 && languageFallback.Length > 0)
                        {
                            if (languageMode is not ("visitor_preferred" or "server_preferred") || !WireDecoder.IsLanguage(languageFallback)) throw WireDecoder.Invalid("Invalid disclosure language settings.");
                            state = state with { Language = new LanguageSettings(languageMode, languageFallback, true) };
                            details = details with { VisitorPreferredDisclosureLanguageMode = languageMode, VisitorFallbackDisclosureLanguageBcp47 = languageFallback };
                        }
                    }
                    snapshot = snapshot with { ChannelDetails = details with { DisplayName = name } };
                    break;
                }
            default: throw WireDecoder.Invalid($"Unsupported push instruction: {instruction.Instruction}.");
        }
        snapshot = CollectDetached(old, snapshot);
        foreach (var pair in snapshot.Configurations)
        {
            if (pair.Value.PlacementRefs.Any(changedPlacements.Contains) || pair.Value.Slots.Values.SelectMany(slot => slot.Values).Select(text => text.TemplateRef).OfType<string>().Any(changedTemplates.Contains))
                changedConfigurations.Add(pair.Key);
        }
        state = ContentStateReconciler.Reconcile(state, snapshot, time.GetUtcNow(), (page, item) =>
            (page.PageUrl == changedPage && item.ContentId == changedContent) ||
            (item.ConfigurationRef is { } reference && changedConfigurations.Contains(reference)));
        await repository.CommitAsync(Log(state, instruction, true, null), ct).ConfigureAwait(false);
        return new PushApplied(instruction.Instruction, Reference(instruction));
    }

    private static ImmutableArray<ContentPage> UpsertPage(ImmutableArray<ContentPage> pages, string url, ContentItem item)
    {
        var result = pages.ToBuilder();
        for (var i = 0; i < result.Count; i++)
        {
            if (result[i].PageUrl != url) continue;
            var items = result[i].Content.ToBuilder();
            for (var j = 0; j < items.Count; j++)
                if (items[j].ContentId == item.ContentId) { items[j] = item with { LocalId = items[j].LocalId, ReconciledIssues = items[j].ReconciledIssues }; result[i] = result[i] with { Content = items.ToImmutable() }; return result.ToImmutable(); }
            items.Add(item);
            result[i] = result[i] with { Content = items.ToImmutable() };
            return result.ToImmutable();
        }
        result.Add(new ContentPage(url, [item]));
        return result.ToImmutable();
    }

    private static PullSnapshot Bundled(PullSnapshot state, JsonValue data, HashSet<string> changedConfigurations, HashSet<string> changedPlacements, HashSet<string> changedTemplates)
    {
        if (WireDecoder.Optional(data, "configurations") is { } configurations)
        {
            var entries = WireDecoder.Map(configurations, WireDecoder.DecodeConfiguration);
            changedConfigurations.UnionWith(entries.Keys);
            state = state with { Configurations = state.Configurations.SetItems(entries) };
        }
        if (WireDecoder.Optional(data, "placements") is { } placements)
        {
            var entries = WireDecoder.Map(placements, WireDecoder.DecodePlacement);
            changedPlacements.UnionWith(entries.Keys);
            state = state with { Placements = state.Placements.SetItems(entries) };
        }
        if (WireDecoder.Optional(data, "textTemplates") is { } templates)
        {
            var entries = WireDecoder.Map(templates, WireDecoder.DecodeTextTemplate);
            changedTemplates.UnionWith(entries.Keys);
            state = state with { TextTemplates = state.TextTemplates.SetItems(entries) };
        }
        return state;
    }

    private static PullSnapshot CollectDetached(PullSnapshot old, PullSnapshot next)
    {
        var previousConfigurations = old.Pages.SelectMany(page => page.Content).Select(item => item.ConfigurationRef).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var currentConfigurations = next.Pages.SelectMany(page => page.Content).Select(item => item.ConfigurationRef).OfType<string>().ToHashSet(StringComparer.Ordinal);
        next = next with { Configurations = next.Configurations.RemoveRange(previousConfigurations.Except(currentConfigurations)) };
        var oldPlacements = old.Configurations.Values.SelectMany(config => config.PlacementRefs).ToHashSet(StringComparer.Ordinal);
        var newPlacements = next.Configurations.Values.SelectMany(config => config.PlacementRefs).ToHashSet(StringComparer.Ordinal);
        var oldTemplates = old.Configurations.Values.SelectMany(config => config.Slots.Values).SelectMany(slot => slot.Values).Select(text => text.TemplateRef).OfType<string>().ToHashSet(StringComparer.Ordinal);
        var newTemplates = next.Configurations.Values.SelectMany(config => config.Slots.Values).SelectMany(slot => slot.Values).Select(text => text.TemplateRef).OfType<string>().ToHashSet(StringComparer.Ordinal);
        return next with { Placements = next.Placements.RemoveRange(oldPlacements.Except(newPlacements)), TextTemplates = next.TextTemplates.RemoveRange(oldTemplates.Except(newTemplates)) };
    }
}
