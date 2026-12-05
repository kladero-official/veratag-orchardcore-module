using System.Collections.Immutable;
using Kladero.VeraTag.OrchardCore.Core;

namespace Kladero.VeraTag.OrchardCore.Persistence;

public sealed record TenantState(
    string ProtectedApiKey,
    string ProtectedPushSecret,
    string VerificationToken,
    bool PushEnabled,
    PushStatus? PushConfiguration,
    PullSnapshot? Snapshot,
    LanguageSettings Language,
    Attempt Attempt,
    bool HasConnected,
    long BatchId,
    string? StoredAt,
    DateTimeOffset NextPull,
    DateTimeOffset NextRenderer,
    DateTimeOffset? Heartbeat,
    ImmutableArray<PushLog> History,
    string? LastPushReceivedAt,
    ImmutableDictionary<string, RenderStatus> RenderStatuses,
    ImmutableDictionary<string, string> RenderDigests,
    long NextContentId,
    long NextIssueId,
    long Revision)
{
    public static TenantState Fresh(DateTimeOffset now) => new(
        "", "", "", false, null, null, new LanguageSettings("", "", false),
        new Attempt(0, "", "", false, null, "local-plugin", ""), false, 0, null,
        now, now.AddMinutes(45), null, [], null, ImmutableDictionary<string, RenderStatus>.Empty, ImmutableDictionary<string, string>.Empty,
        1, 1, 0);
}
