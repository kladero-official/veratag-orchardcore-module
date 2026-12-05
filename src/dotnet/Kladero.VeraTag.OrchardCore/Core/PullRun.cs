namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record PullRun(long? EntryCount, Attempt LastPullSynchronizationStatus, string? NextPullSynchronizationAt, int StoredContentCount, string? StoredContentSynchronizedAt, long? BatchId, string Message, bool Ok);
