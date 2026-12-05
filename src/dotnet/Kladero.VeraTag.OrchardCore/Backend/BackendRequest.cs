namespace Kladero.VeraTag.OrchardCore.Backend;

public sealed record BackendRequest(byte[]? Body = null, string? Version = null, bool? Enabled = null);
