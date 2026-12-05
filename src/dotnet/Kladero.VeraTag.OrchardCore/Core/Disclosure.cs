using System.Collections.Immutable;

namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record Disclosure(string Type, DisclosureInformation DisclosureInformation, ImmutableArray<ResolvedPlacement> DisclosurePlacements);
