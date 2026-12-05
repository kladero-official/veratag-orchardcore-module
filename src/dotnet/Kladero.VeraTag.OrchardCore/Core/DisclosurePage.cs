using System.Collections.Immutable;

namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record DisclosurePage(string Site, string Page, ImmutableArray<ContentRecord> ContentRecords);
