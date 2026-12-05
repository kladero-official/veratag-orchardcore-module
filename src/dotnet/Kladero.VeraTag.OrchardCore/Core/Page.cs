using System.Collections.Immutable;

namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record Page<T>(ImmutableArray<T> Content, int TotalPages, int TotalElements, int PageNumber, int PageSize, bool First, bool Last, int NumberOfElements, bool Empty);
