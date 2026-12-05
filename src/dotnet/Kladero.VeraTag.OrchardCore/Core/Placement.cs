using System.Collections.Immutable;

namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record Placement(string Name, ImmutableArray<Issue> Issues, PlacementSchema Schema, RenderRequirement RenderScript, JsonValue RawParams, ImmutableDictionary<string, string> SlotBindings);
