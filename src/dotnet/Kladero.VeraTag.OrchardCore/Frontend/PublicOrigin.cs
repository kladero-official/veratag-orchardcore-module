using Kladero.VeraTag.OrchardCore.Core;
using OrchardCore.Environment.Shell;
using OrchardCore.Settings;

namespace Kladero.VeraTag.OrchardCore.Frontend;

public sealed class PublicOrigin(ISiteService site, ShellSettings tenant)
{
    public async Task<Uri> GetAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var settings = await site.GetSiteSettingsAsync().ConfigureAwait(false);
        if (!string.IsNullOrEmpty(tenant.RequestUrlPrefix) || !Uri.TryCreate(settings.BaseUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || uri.UserInfo.Length != 0 || uri.AbsolutePath != "/" || uri.Query.Length != 0 || uri.Fragment.Length != 0) throw new DomainException(new DomainError("public_origin_required", "Configure a distinct public HTTPS origin for this tenant.", 409));
        return uri;
    }
    public async Task<string> ReceivingUrlAsync(CancellationToken ct) => new Uri(await GetAsync(ct).ConfigureAwait(false), "/veratag/v1/push-api/receive").AbsoluteUri;
}
