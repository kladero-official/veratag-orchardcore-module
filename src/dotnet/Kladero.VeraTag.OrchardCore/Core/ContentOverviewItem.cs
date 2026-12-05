using System.Collections.Immutable;

namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record ContentOverviewItem(string Id, string PageUrl, string ContentType, string ContentHtmlTag, JsonValue ContentDisplay, string? DisclosureType, string? ConfigurationRef, string? ConfigurationName, bool? IsDisclosed, ImmutableArray<Issue> Issues);
