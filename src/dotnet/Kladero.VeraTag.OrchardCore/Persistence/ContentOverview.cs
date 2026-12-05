using System.Collections.Immutable;
using Kladero.VeraTag.OrchardCore.Core;

namespace Kladero.VeraTag.OrchardCore.Persistence;

public static class ContentOverview
{
    private static readonly string[] SearchedDisplayKeys = ["text", "caption"];
    public static Page<T> Paginate<T>(IEnumerable<T> rows, int page, int size)
    {
        var all = rows.ToImmutableArray();
        var pages = (int)(((long)all.Length + size - 1) / size);
        var result = all.Skip((int)Math.Min(int.MaxValue, (long)(page - 1) * size)).Take(size).ToImmutableArray();
        return new Page<T>(result, pages, all.Length, page, size, page == 1, page >= pages, result.Length, result.IsEmpty);
    }

    public static Page<ContentOverviewItem> Query(PullSnapshot? snapshot, ContentQuery query)
    {
        if (snapshot is null) return Paginate<ContentOverviewItem>([], query.PageNumber, query.PageSize);
        var items = snapshot.Pages.SelectMany(page => page.Content.Select(item => (Item: new ContentOverviewItem(
            item.ContentId, page.PageUrl, item.ContentType, item.ContentHtmlTag, item.ContentDisplay, item.DisclosureType,
            item.ConfigurationRef, item.ConfigurationRef is { } reference && snapshot.Configurations.TryGetValue(reference, out var configuration) ? configuration.Name : null,
            item.ConfigurationRef is null ? null : item.ShouldBeDisclosed == true, item.ReconciledIssues), Index: item.LocalId, Disclosed: item.ShouldBeDisclosed == true)));
        var filtered = items.Where(row => Matches(row.Item, row.Disclosed, query));
        var ascending = query.SortDir == "asc";
        var sorted = query.SortBy switch
        {
            "CONTENT_TYPE" => ascending ? filtered.OrderBy(row => row.Item.ContentType, StringComparer.Ordinal) : filtered.OrderByDescending(row => row.Item.ContentType, StringComparer.Ordinal),
            "DISCLOSURE_TYPE" => ascending ? filtered.OrderBy(row => row.Item.DisclosureType, StringComparer.Ordinal) : filtered.OrderByDescending(row => row.Item.DisclosureType, StringComparer.Ordinal),
            "PAGE_URL" => ascending ? filtered.OrderBy(row => row.Item.PageUrl, StringComparer.Ordinal) : filtered.OrderByDescending(row => row.Item.PageUrl, StringComparer.Ordinal),
            _ => ascending ? filtered.OrderBy(row => row.Index) : filtered.OrderByDescending(row => row.Index),
        };
        return Paginate(sorted.ThenBy(row => row.Index).Select(row => row.Item), query.PageNumber, query.PageSize);
    }

    private static bool Matches(ContentOverviewItem item, bool storedDisclosed, ContentQuery query)
    {
        if (!query.ContentTypes.IsEmpty && !query.ContentTypes.Contains(item.ContentType)) return false;
        if (!query.DisclosureTypes.IsEmpty && (item.DisclosureType is null || !query.DisclosureTypes.Contains(item.DisclosureType))) return false;
        if (!query.PageUrls.IsEmpty && !query.PageUrls.Contains(item.PageUrl)) return false;
        if (query.IsDisclosed is { } disclosed && storedDisclosed != disclosed) return false;
        if (!query.IssueImpacts.IsEmpty && !(item.Issues.IsEmpty && query.IssueImpacts.Contains("none")) && !item.Issues.Any(issue => query.IssueImpacts.Contains(issue.Impact))) return false;
        if (query.SearchText.Length == 0 || item.Id.Contains(query.SearchText, StringComparison.OrdinalIgnoreCase)) return true;
        return item.ContentDisplay is JsonValue.Object display && SearchedDisplayKeys.Any(key => display.Values.GetValueOrDefault(key) is JsonValue.Text text && text.Value.Contains(query.SearchText, StringComparison.OrdinalIgnoreCase));
    }
}
