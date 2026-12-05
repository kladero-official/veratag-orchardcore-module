using Kladero.VeraTag.OrchardCore.Backend;
using Kladero.VeraTag.OrchardCore.Core;
using Kladero.VeraTag.OrchardCore.Frontend;
using Kladero.VeraTag.OrchardCore.Persistence;

namespace Kladero.VeraTag.OrchardCore.Synchronization;

public sealed class ResetService(StateRepository repository, ProtectedSettings credentials, BackendClient backend, RendererFileStore files, TimeProvider time, TenantMutationLock mutationLock)
{
    public Task<RemoveConnectionResult> RemoveConnectionAsync(CancellationToken ct) => mutationLock.RunAsync(async () =>
    {
        var state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
        var key = WireDecoder.Require(credentials.Read(state.ProtectedApiKey));
        string? warning = null;
        if (key.Length > 0)
        {
            var response = await backend.SendAsync(BackendOperation.PushRemove, key, new BackendRequest(), state, ct).ConfigureAwait(false);
            if (!response.Ok) warning = BackendErrorDescriber.Describe(response, BackendOperation.PushRemove).Message;
        }
        await ResetLocalAsync(state, ct).ConfigureAwait(false);
        return new RemoveConnectionResult(true, warning);
    }, ct);

    public async Task<TenantState> ResetLocalAsync(TenantState state, CancellationToken ct)
    {
        var root = files.Root;
        var quarantine = root + "-quarantine-" + Guid.NewGuid().ToString("N");
        var moved = false;
        var committed = false;
        try
        {
            if (Directory.Exists(root)) { files.EnsureDirectory(); Directory.Move(root, quarantine); moved = true; }
            var fresh = TenantState.Fresh(time.GetUtcNow()) with { Revision = state.Revision };
            var result = await repository.CommitAsync(fresh, ct).ConfigureAwait(false);
            committed = true;
            if (moved) Directory.Delete(quarantine, true);
            return result;
        }
        finally
        {
            if (moved && !committed && Directory.Exists(quarantine)) Directory.Move(quarantine, root);
        }
    }
}
