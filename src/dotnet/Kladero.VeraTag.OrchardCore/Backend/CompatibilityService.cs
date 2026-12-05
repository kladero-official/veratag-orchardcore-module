using Kladero.VeraTag.OrchardCore.Core;
using Kladero.VeraTag.OrchardCore.Persistence;

namespace Kladero.VeraTag.OrchardCore.Backend;

public sealed class CompatibilityService(BackendClient backend, ProtectedSettings credentials)
{
    public async Task<CompatibilityStatus> CheckAsync(TenantState state, CancellationToken ct)
    {
        var key = WireDecoder.Require(credentials.Read(state.ProtectedApiKey));
        if (key.Length == 0) return new CompatibilityStatus("ok", null);
        var response = await backend.SendAsync(BackendOperation.PushStatus, key, new BackendRequest(), state, ct).ConfigureAwait(false);
        var envelope = BackendErrorDescriber.Envelope(response);
        return envelope.Status switch
        {
            "CMS_PLUGIN_UPDATE_REQUIRED" => new CompatibilityStatus("update_required", envelope.Message ?? "This module version is no longer supported. Please update."),
            "CMS_PLUGIN_DISABLED" => new CompatibilityStatus("disabled", envelope.Message ?? "This integration is currently disabled on the vera[tag] platform."),
            _ => new CompatibilityStatus("ok", null),
        };
    }
}
