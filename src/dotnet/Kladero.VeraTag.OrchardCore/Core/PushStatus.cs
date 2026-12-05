namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record PushStatus(bool Configured, bool Enabled, string? EndpointUrl, bool HasCredential, string? SecretStub, string? LastPushAttemptAt, string? LastPushAttemptStatus, string? LastPushAttemptStatusMessage, string? LastSuccessfulPushAt, string? LastSuccessfulPushMessage, string ReceivingUrl);
