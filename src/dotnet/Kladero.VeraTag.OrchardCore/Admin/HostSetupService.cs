using System.Collections.Immutable;
using Kladero.VeraTag.OrchardCore.Core;
using Kladero.VeraTag.OrchardCore.Frontend;
using Kladero.VeraTag.OrchardCore.Persistence;
using OrchardCore.Environment.Shell;
using OrchardCore.Settings;

namespace Kladero.VeraTag.OrchardCore.Admin;

public sealed class HostSetupService(StateRepository repository, RendererFileStore storage, ISiteService site, ShellSettings tenant, TimeProvider time)
{
    public Task<HostSetupStatus> CheckAsync(CancellationToken ct) => CheckCoreAsync(false, ct);

    private async Task<HostSetupStatus> CheckCoreAsync(bool createStorage, CancellationToken ct)
    {
        var state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
        var settings = await site.GetSiteSettingsAsync().ConfigureAwait(false);
        var publicUrl = string.IsNullOrEmpty(tenant.RequestUrlPrefix) && Uri.TryCreate(settings.BaseUrl, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps && uri.UserInfo.Length == 0 && uri.AbsolutePath == "/" && uri.Query.Length == 0 && uri.Fragment.Length == 0;
        var storageProbe = storage.ProbeStorage(createStorage);
        var storageDetail = "Mount writable persistent tenant application data and keep it outside the public web root.";
        if (storageProbe is Result<bool>.Failure failure) storageDetail += " " + failure.Error.Message;
        else storageDetail += " Local write, read, rename and delete succeeded; persistence across deployments requires host confirmation.";
        var schedulerHealthy = state.Heartbeat is { } heartbeat && heartbeat <= time.GetUtcNow() && time.GetUtcNow() - heartbeat <= TimeSpan.FromMinutes(2);
        List<HostSetupCheck> checks = [
            new("public-url", "Public site URL", publicUrl ? "ok" : "action_required", "Set the site’s Base URL in Orchard Core site settings to its public HTTPS origin. Use a distinct domain for this tenant."),
            new("background-service", "Background synchronization", schedulerHealthy ? "ok" : "warning", "Keep the Orchard Core application running and its background service enabled. Pull and renderer recovery run automatically."),
            new("storage", "Persistent renderer storage", storageProbe is Result<bool>.Success ? "ok" : "action_required", storageDetail),
        ];
        // Only an incoming push can change this row, so it is listed only while push is enabled.
        if (state.PushEnabled)
            checks.Add(new("proxy", "Push endpoint access", state.LastPushReceivedAt is not null && state.History.Any(entry => entry.AppliedSuccessfully) ? "ok" : "warning", "Forward the Authorization header and allow POST /veratag/v1/push-api/receive without redirecting to sign-in."));
        return new HostSetupStatus("Extension setup", [.. checks], "Check setup", checks.Any(check => check.State == "action_required"));
    }

    public Task<HostSetupStatus> ApplyAsync(CancellationToken ct) => CheckCoreAsync(true, ct);
}
