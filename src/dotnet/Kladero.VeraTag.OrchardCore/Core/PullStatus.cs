namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record PullStatus(long? EntryCount, Attempt LastPullSynchronizationStatus, string? NextPullSynchronizationAt, int StoredContentCount, string? StoredContentSynchronizedAt);
