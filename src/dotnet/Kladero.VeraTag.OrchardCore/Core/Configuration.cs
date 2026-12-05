using System.Collections.Immutable;

namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record Configuration(string Name, ImmutableArray<Issue> Issues, ImmutableArray<string> PlacementRefs, ImmutableDictionary<string, ImmutableDictionary<string, SlotText>> Slots);
