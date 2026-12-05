namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record ResolvedPlacement(string PlacementName, PlacementSchema PlacementConfigSchema, JsonValue Params);
