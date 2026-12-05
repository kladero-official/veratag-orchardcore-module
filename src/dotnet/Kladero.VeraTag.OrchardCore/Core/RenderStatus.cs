namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record RenderStatus(string FileName, string RequiredVersion, string? CachedVersion, bool LastFetchOk, string? LastFetchErrorMessage, string? LastFetchAt);
