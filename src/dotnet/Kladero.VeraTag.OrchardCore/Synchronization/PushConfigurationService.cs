using System.Security.Cryptography;
using Kladero.VeraTag.OrchardCore.Backend;
using Kladero.VeraTag.OrchardCore.Core;
using Kladero.VeraTag.OrchardCore.Persistence;
using Kladero.VeraTag.OrchardCore.Frontend;

namespace Kladero.VeraTag.OrchardCore.Synchronization;

public sealed class PushConfigurationService(StateRepository repository, ProtectedSettings credentials, BackendClient backend, PublicOrigin origin, TenantMutationLock mutationLock)
{
    public static PushStatus Empty(string receivingUrl) => new(false, false, null, false, null, null, null, null, null, null, receivingUrl);

    public async Task<PushStatus> StatusAsync(TenantState state, CancellationToken ct)
    {
        var receiving = await origin.ReceivingUrlAsync(ct).ConfigureAwait(false);
        var key = WireDecoder.Require(credentials.Read(state.ProtectedApiKey));
        if (key.Length == 0) return Empty(receiving);
        var response = await SendAsync(state, BackendOperation.PushStatus, new BackendRequest(), ct).ConfigureAwait(false);
        return Decode(response, receiving);
    }

    public Task<PushStatus> ConfigureAsync(CancellationToken ct) => mutationLock.RunAsync(async () =>
    {
        var state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
        var receiving = await origin.ReceivingUrlAsync(ct).ConfigureAwait(false);
        var secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var response = await SendAsync(state, BackendOperation.PushConfigure, new BackendRequest(WireJson.Encode(new { endpointUrl = receiving, secret })), ct).ConfigureAwait(false);
        var status = Decode(response, receiving);
        await repository.CommitAsync(state with { ProtectedPushSecret = credentials.Protect(secret), PushEnabled = status.Enabled, PushConfiguration = status }, ct).ConfigureAwait(false);
        return status;
    }, ct);

    public Task<PushStatus> SetEnabledAsync(bool enabled, CancellationToken ct) => mutationLock.RunAsync(async () =>
    {
        var state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
        var response = await SendAsync(state, BackendOperation.PushEnable, new BackendRequest(WireJson.Encode(new { enabled }), Enabled: enabled), ct).ConfigureAwait(false);
        var status = Decode(response, await origin.ReceivingUrlAsync(ct).ConfigureAwait(false));
        await repository.CommitAsync(state with { PushEnabled = status.Enabled, PushConfiguration = status }, ct).ConfigureAwait(false);
        return status;
    }, ct);

    public Task<PushStatus> RemoveAsync(CancellationToken ct) => mutationLock.RunAsync(async () =>
    {
        var state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
        var response = await SendAsync(state, BackendOperation.PushRemove, new BackendRequest(), ct).ConfigureAwait(false);
        var receiving = await origin.ReceivingUrlAsync(ct).ConfigureAwait(false);
        var status = string.IsNullOrWhiteSpace(System.Text.Encoding.UTF8.GetString(response.Body)) ? Empty(receiving) : Decode(response, receiving);
        await repository.CommitAsync(state with { PushEnabled = false, ProtectedPushSecret = "", PushConfiguration = status }, ct).ConfigureAwait(false);
        return status;
    }, ct);

    private async Task<BackendResponse> SendAsync(TenantState state, BackendOperation operation, BackendRequest request, CancellationToken ct)
    {
        var key = WireDecoder.Require(credentials.Read(state.ProtectedApiKey));
        if (key.Length == 0) throw new DomainException(new DomainError("veratag_push_api_missing_api_key", "Missing Pull Synchronization API Key.", 400));
        var response = await backend.SendAsync(operation, key, request, state, ct).ConfigureAwait(false);
        if (!response.Ok) throw new DomainException(BackendErrorDescriber.Describe(response, operation));
        return response;
    }

    private static PushStatus Decode(BackendResponse response, string receiving) => WireDecoder.Require(WireDecoder.Decode(response.Body, value =>
    {
        var fields = WireDecoder.Object(value).Values.SetItem("receivingUrl", new JsonValue.Text(receiving));
        if (!fields.ContainsKey("hasCredential") && fields.TryGetValue("hasSecret", out var hasSecret))
            fields = fields.Add("hasCredential", new JsonValue.Boolean(WireDecoder.Boolean(hasSecret)));
        return WireDecoder.DecodePushStatus(new JsonValue.Object(fields));
    }));
}
