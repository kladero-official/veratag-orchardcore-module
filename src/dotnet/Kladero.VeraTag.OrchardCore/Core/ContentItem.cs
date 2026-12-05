using System.Collections.Immutable;

namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record ContentItem(string ContentId, string ContentType, string ContentHtmlTag, JsonValue ContentDisplay, string? DisclosureType, string? ConfigurationRef, bool? ShouldBeDisclosed, ImmutableArray<Issue> Issues)
{
    public long LocalId { get; init; }
    public ImmutableArray<Issue> ReconciledIssues { get; init; } = [];
}
