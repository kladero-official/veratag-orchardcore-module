using System.Collections.Immutable;
using Kladero.VeraTag.OrchardCore.Core;

namespace Kladero.VeraTag.OrchardCore.Persistence;

public static class IssueAggregator
{
    public static ImmutableArray<Issue> Aggregate(ContentItem item, PullSnapshot snapshot)
    {
        var issues = item.Issues.ToBuilder();
        if (item.ConfigurationRef is { } reference && snapshot.Configurations.TryGetValue(reference, out var configuration))
        {
            issues.AddRange(configuration.Issues);
            foreach (var placementRef in configuration.PlacementRefs)
                if (snapshot.Placements.TryGetValue(placementRef, out var placement)) issues.AddRange(placement.Issues);
            foreach (var templateRef in configuration.Slots.Values.SelectMany(slot => slot.Values).Select(text => text.TemplateRef).OfType<string>().Distinct(StringComparer.Ordinal))
                if (snapshot.TextTemplates.TryGetValue(templateRef, out var template)) issues.AddRange(template.Issues);
        }
        return issues.ToImmutable();
    }
}
