using Kladero.VeraTag.OrchardCore.Core;
using Kladero.VeraTag.OrchardCore.Synchronization;

namespace Kladero.VeraTag.OrchardCore.Persistence;

public static class ContentStateReconciler
{
    public static TenantState Reconcile(TenantState state, PullSnapshot snapshot, DateTimeOffset now, Func<ContentPage, ContentItem, bool> affected)
    {
        var nextContentId = state.NextContentId;
        var nextIssueId = state.NextIssueId;
        var pages = snapshot.Pages.ToBuilder();
        for (var pageIndex = 0; pageIndex < pages.Count; pageIndex++)
        {
            var page = pages[pageIndex];
            var items = page.Content.ToBuilder();
            for (var itemIndex = 0; itemIndex < items.Count; itemIndex++)
            {
                var item = items[itemIndex];
                var isNew = item.LocalId == 0;
                if (isNew)
                {
                    item = item with { LocalId = nextContentId };
                    nextContentId = checked(nextContentId + 1);
                }
                if (isNew || affected(page, item))
                {
                    var issues = IssueAggregator.Aggregate(item, snapshot).ToBuilder();
                    for (var issueIndex = 0; issueIndex < issues.Count; issueIndex++)
                    {
                        var issue = issues[issueIndex];
                        var detectedAt = issue.DetectedAt is null ? PullService.Utc(now) : issue.DetectedAt;
                        issues[issueIndex] = issue with { Id = nextIssueId, DetectedAt = detectedAt };
                        nextIssueId = checked(nextIssueId + 1);
                    }
                    item = item with { ReconciledIssues = issues.ToImmutable() };
                }
                items[itemIndex] = item;
            }
            pages[pageIndex] = page with { Content = items.ToImmutable() };
        }
        return state with { Snapshot = snapshot with { Pages = pages.ToImmutable() }, NextContentId = nextContentId, NextIssueId = nextIssueId };
    }
}
