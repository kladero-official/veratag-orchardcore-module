using System.Globalization;
using Kladero.VeraTag.OrchardCore.Backend;
using Kladero.VeraTag.OrchardCore.Core;
using Kladero.VeraTag.OrchardCore.Persistence;

namespace Kladero.VeraTag.OrchardCore.Synchronization;

public sealed class PullService(StateRepository repository, ProtectedSettings credentials, BackendClient backend, TimeProvider time, TenantMutationLock mutationLock, RendererReconciler renderers)
{
    public static string Utc(DateTimeOffset value) => value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    public static PullStatus Status(TenantState state) => new(state.Attempt.ReceivedDisclosureEntryCount, state.Attempt, Utc(state.NextPull), state.Snapshot?.Pages.Sum(page => page.Content.Length) ?? 0, state.StoredAt);

    public Task<PullRun> RunAsync(CancellationToken ct) => mutationLock.RunAsync(async () => await RunLockedAsync(await repository.ReadSettingsAsync(ct).ConfigureAwait(false), ct).ConfigureAwait(false), ct);

    public async Task<PullRun> RunLockedAsync(TenantState state, CancellationToken ct)
    {
        var key = WireDecoder.Require(credentials.Read(state.ProtectedApiKey));
        var response = await backend.SendAsync(BackendOperation.Pull, key, new BackendRequest(), state, ct).ConfigureAwait(false);
        var decoded = response.Ok ? WireDecoder.DecodeSnapshot(response.Body) : new Result<PullSnapshot>.Failure(BackendErrorDescriber.Describe(response, BackendOperation.Pull));
        var now = time.GetUtcNow();
        var success = decoded is Result<PullSnapshot>.Success;
        string message;
        long? received = null;
        if (decoded is Result<PullSnapshot>.Success valid)
        {
            var snapshot = valid.Value;
            received = snapshot.Pages.Sum(page => (long)page.Content.Length);
            message = "Pull synchronization completed successfully.";
            state = ContentStateReconciler.Reconcile(state, snapshot, now, static (_, _) => true) with
            {
                Language = new LanguageSettings(snapshot.ChannelDetails.VisitorPreferredDisclosureLanguageMode, snapshot.ChannelDetails.VisitorFallbackDisclosureLanguageBcp47, true),
                HasConnected = true,
                BatchId = checked(state.BatchId + 1),
                StoredAt = Utc(now),
            };
        }
        else if (decoded is Result<PullSnapshot>.Failure failed) message = failed.Error.Message;
        else throw new InvalidOperationException("Unknown pull result.");
        state = await repository.CommitAsync(state with
        {
            Attempt = new Attempt(response.StatusCode, response.StatusText, message, success, received,
                response.TransportFailure == "Missing Pull Synchronization API Key." ? "local-plugin" : response.Ok ? "remote-backend-response" : "remote-http-protocol", Utc(now)),
            NextPull = now.AddMinutes(45),
        }, ct).ConfigureAwait(false);
        if (success)
        {
            await renderers.ReconcileLockedAsync(state, ct).ConfigureAwait(false);
            state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
        }
        state = await repository.CommitAsync(state with { NextPull = time.GetUtcNow().AddMinutes(45) }, ct).ConfigureAwait(false);
        var status = Status(state);
        return new PullRun(status.EntryCount, status.LastPullSynchronizationStatus, status.NextPullSynchronizationAt, status.StoredContentCount, status.StoredContentSynchronizedAt, success ? state.BatchId : null, message, success);
    }
}
