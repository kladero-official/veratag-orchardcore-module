using System.Collections.Immutable;
using System.Globalization;
using Kladero.VeraTag.OrchardCore.Core;

namespace Kladero.VeraTag.OrchardCore.Frontend;

public static class PlacementResolver
{
    public static Result<ResolvedPlacement> Resolve(Placement placement, ImmutableDictionary<string, string> slots)
    {
        if (string.IsNullOrWhiteSpace(placement.Name) || string.IsNullOrWhiteSpace(placement.Schema.SchemaName) || string.IsNullOrWhiteSpace(placement.Schema.SchemaVersion)) return Failure("Invalid placement identification.");
        var parameters = placement.RawParams is JsonValue.Array { Values.IsEmpty: true } ? new JsonValue.Object(ImmutableDictionary<string, JsonValue>.Empty) : placement.RawParams;
        if (parameters is not JsonValue.Object) return Failure("Placement parameters must be an object.");
        parameters = NormalizeEmptyObjects(parameters);
        foreach (var binding in placement.SlotBindings.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            if (!slots.TryGetValue(binding.Value, out var text) || string.IsNullOrWhiteSpace(text)) return Failure("Missing placement slot.");
            var path = binding.Key.Split('.');
            if (path.Any(string.IsNullOrWhiteSpace)) return Failure("Invalid placement parameter path.");
            var resolved = Set(parameters, path, 0, new JsonValue.Text(text));
            if (resolved is null) return Failure("Placement parameter path is not an object.");
            parameters = resolved;
        }
        return new Result<ResolvedPlacement>.Success(new ResolvedPlacement(placement.Name, placement.Schema, NormalizeEmptyObjects(parameters)));
    }

    private static JsonValue NormalizeEmptyObjects(JsonValue value) => value switch
    {
        JsonValue.Object obj => new JsonValue.Object(obj.Values.ToImmutableDictionary(pair => pair.Key, pair =>
            (pair.Key is "content" or "compositionAccessibility" or "compositionAppearance" or "compositionBehaviour" or "compositionPlacement") && pair.Value is JsonValue.Array { Values.IsEmpty: true }
                ? new JsonValue.Object(ImmutableDictionary<string, JsonValue>.Empty)
                : NormalizeEmptyObjects(pair.Value), StringComparer.Ordinal)),
        JsonValue.Array array => new JsonValue.Array(array.Values.Select(NormalizeEmptyObjects).ToImmutableArray()),
        _ => value,
    };

    private static Result<ResolvedPlacement> Failure(string message) => new Result<ResolvedPlacement>.Failure(new DomainError("invalid_placement", message, 422));

    private static JsonValue? Set(JsonValue current, string[] path, int index, JsonValue value)
    {
        if (index == path.Length) return value;
        if (current is JsonValue.Object obj)
        {
            var child = obj.Values.GetValueOrDefault(path[index]) ?? new JsonValue.Object(ImmutableDictionary<string, JsonValue>.Empty);
            var updated = Set(child, path, index + 1, value);
            return updated is null ? null : new JsonValue.Object(obj.Values.SetItem(path[index], updated));
        }
        if (current is JsonValue.Array array && int.TryParse(path[index], NumberStyles.None, CultureInfo.InvariantCulture, out var position) && position >= 0 && position <= array.Values.Length && position.ToString(CultureInfo.InvariantCulture) == path[index])
        {
            var child = position == array.Values.Length ? new JsonValue.Object(ImmutableDictionary<string, JsonValue>.Empty) : array.Values[position];
            var updated = Set(child, path, index + 1, value);
            if (updated is null) return null;
            return new JsonValue.Array(position == array.Values.Length ? array.Values.Add(updated) : array.Values.SetItem(position, updated));
        }
        return null;
    }
}
