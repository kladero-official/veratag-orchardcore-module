using System.Collections.Immutable;

namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record RenderSyncResponse(bool Ok, string Message, ImmutableArray<RenderStatus> Statuses);
