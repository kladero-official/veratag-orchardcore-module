namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record ChannelDetails(string? DisplayName, ChannelPaths Paths, string VisitorPreferredDisclosureLanguageMode, string VisitorFallbackDisclosureLanguageBcp47, EmbeddedPush? PushApiStatus);
