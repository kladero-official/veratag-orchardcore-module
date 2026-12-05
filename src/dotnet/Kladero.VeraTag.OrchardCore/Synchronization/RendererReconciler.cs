using System.Collections.Immutable;
using Kladero.VeraTag.OrchardCore.Backend;
using Kladero.VeraTag.OrchardCore.Core;
using Kladero.VeraTag.OrchardCore.Frontend;
using Kladero.VeraTag.OrchardCore.Persistence;
using Microsoft.Extensions.Logging;

namespace Kladero.VeraTag.OrchardCore.Synchronization;

public sealed class RendererReconciler(StateRepository repository, RendererFileStore storage, ProtectedSettings credentials, BackendClient backend, TenantMutationLock mutationLock, TimeProvider time, ILogger<RendererReconciler> logger)
{
    public Task<RenderSyncResponse> ReconcileAsync(CancellationToken ct) => mutationLock.RunAsync(async () => await ReconcileLockedAsync(await repository.ReadSettingsAsync(ct).ConfigureAwait(false), ct).ConfigureAwait(false), ct);

    public async Task<RenderSyncResponse> ReconcileLockedAsync(TenantState state, CancellationToken ct)
    {
        var required = state.Snapshot is null ? [] : state.Snapshot.Placements.OrderBy(pair => pair.Key, StringComparer.Ordinal).Select(pair => pair.Value.RenderScript).Distinct().ToImmutableArray();
        var statuses = ImmutableDictionary.CreateBuilder<string, RenderStatus>(StringComparer.Ordinal);
        var digests = ImmutableDictionary.CreateBuilder<string, string>(StringComparer.Ordinal);
        var key = WireDecoder.Require(credentials.Read(state.ProtectedApiKey));
        foreach (var group in required.GroupBy(item => item.FileName, StringComparer.Ordinal))
        {
            var item = group.First();
            var previous = state.RenderStatuses.GetValueOrDefault(item.FileName);
            var oldDigest = state.RenderDigests.GetValueOrDefault(item.FileName);
            if (group.Count() > 1 && GeneratedBuildConfig.ErrorLoggingEnabled)
                logger.LogWarning("Conflicting required renderer versions for {FileName}; selecting {Version}.", item.FileName, item.ScriptReleaseVersion);
            if (previous is { } cached && cached.CachedVersion == item.ScriptReleaseVersion && oldDigest is not null && await storage.ReadAsync(item, oldDigest, ct).ConfigureAwait(false) is Result<byte[]>.Success)
            {
                statuses[item.FileName] = cached with { RequiredVersion = item.ScriptReleaseVersion, LastFetchOk = true, LastFetchErrorMessage = null };
                digests[item.FileName] = oldDigest;
                continue;
            }
            var response = await backend.SendAsync(BackendOperation.Renderer, key, new BackendRequest(Version: item.ScriptReleaseVersion), state, ct).ConfigureAwait(false);
            var fetched = response.Ok ? await storage.WriteAsync(item, response.Body, ct).ConfigureAwait(false) : new Result<RendererFile>.Failure(BackendErrorDescriber.Describe(response, BackendOperation.Renderer));
            var at = PullService.Utc(time.GetUtcNow());
            if (fetched is Result<RendererFile>.Success success)
            {
                statuses[item.FileName] = new RenderStatus(item.FileName, item.ScriptReleaseVersion, item.ScriptReleaseVersion, true, null, at);
                digests[item.FileName] = success.Value.Digest;
            }
            else if (fetched is Result<RendererFile>.Failure failure)
            {
                statuses[item.FileName] = new RenderStatus(item.FileName, item.ScriptReleaseVersion, previous?.CachedVersion, false, failure.Error.Message, at);
                if (oldDigest is not null) digests[item.FileName] = oldDigest;
            }
        }
        state = await repository.CommitAsync(state with { RenderStatuses = statuses.ToImmutable(), RenderDigests = digests.ToImmutable(), NextRenderer = time.GetUtcNow().AddMinutes(45) }, ct).ConfigureAwait(false);
        var keep = ImmutableArray.CreateBuilder<(RenderRequirement Requirement, string Digest)>();
        foreach (var status in state.RenderStatuses.Values)
            if (status.CachedVersion is { } version && state.RenderDigests.TryGetValue(status.FileName, out var digest))
                keep.Add((new RenderRequirement(status.FileName, version), digest));
        storage.RemoveUnused(keep.ToImmutable());
        return await StatusAsync(state, ct).ConfigureAwait(false);
    }

    public async Task<RenderSyncResponse> StatusAsync(TenantState state, CancellationToken ct)
    {
        var values = ImmutableArray.CreateBuilder<RenderStatus>();
        if (state.Snapshot is { } snapshot)
        {
            var groups = snapshot.Placements.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => pair.Value.RenderScript).Distinct().GroupBy(item => item.FileName, StringComparer.Ordinal)
                .OrderBy(group => group.Key, StringComparer.Ordinal);
            foreach (var group in groups)
            {
                var item = group.First();
                var previous = state.RenderStatuses.GetValueOrDefault(item.FileName);
                var rowOk = previous is { LastFetchOk: true } && previous.CachedVersion == item.ScriptReleaseVersion;
                string? error = previous?.LastFetchErrorMessage;
                if (rowOk)
                {
                    if (!state.RenderDigests.TryGetValue(item.FileName, out var digest))
                    {
                        rowOk = false;
                        error = "Renderer digest is missing.";
                    }
                    else if (await storage.ReadAsync(item, digest, ct).ConfigureAwait(false) is Result<byte[]>.Failure failure)
                    {
                        rowOk = false;
                        error = failure.Error.Message;
                    }
                }
                values.Add(new RenderStatus(item.FileName, item.ScriptReleaseVersion, previous?.CachedVersion, rowOk, error, previous?.LastFetchAt));
            }
        }
        var rows = values.ToImmutable();
        var ok = rows.All(row => row.LastFetchOk && row.RequiredVersion == row.CachedVersion);
        return new RenderSyncResponse(ok, rows.IsEmpty ? "No render scripts are currently required." : ok ? "All required render scripts are cached." : "One or more required render scripts are missing or stale.", rows);
    }
}
