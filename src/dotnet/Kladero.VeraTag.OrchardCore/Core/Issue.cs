namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record Issue(long? Id, string Reason, string Impact, string Message, string? DetectedAt);
