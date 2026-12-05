using System.Collections.Immutable;

namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record ContentQuery(string SearchText, ImmutableArray<string> ContentTypes, ImmutableArray<string> DisclosureTypes, ImmutableArray<string> PageUrls, bool? IsDisclosed, ImmutableArray<string> IssueImpacts, string SortBy, string SortDir, int PageNumber, int PageSize);
