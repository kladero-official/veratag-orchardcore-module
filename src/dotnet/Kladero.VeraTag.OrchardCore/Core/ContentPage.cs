using System.Collections.Immutable;

namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record ContentPage(string PageUrl, ImmutableArray<ContentItem> Content);
