namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record EmbeddedPush(bool Configured, bool Enabled, bool HasSecret, string? SecretStub, string? LastPushAttemptAt, string? LastPushAttemptStatus, string? LastPushAttemptStatusMessage, string? LastSuccessfulPushAt, string? LastSuccessfulPushMessage);
