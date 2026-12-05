using System.Globalization;
using Kladero.VeraTag.OrchardCore.Core;
using Kladero.VeraTag.OrchardCore.Persistence;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Kladero.VeraTag.OrchardCore.Admin;

public sealed class AdminConfigFactory(StateRepository repository, IAntiforgery antiforgery, LinkGenerator links)
{
    public static string Dashboard(TenantState state)
    {
        var path = state.Snapshot?.ChannelDetails.Paths.ChannelDashboardPath;
        return string.IsNullOrEmpty(path) ? "" : GeneratedBuildConfig.DashboardBaseUrl.TrimEnd('/') + path;
    }

    // A server without a configured culture reports the invariant one; Orchard Core's admin is English then.
    private static string UserLanguage() => CultureInfo.CurrentUICulture.Equals(CultureInfo.InvariantCulture) ? "en" : CultureInfo.CurrentUICulture.Name;

    public async Task<AdminConfig> CreateAsync(AdminPage page, HttpContext context, CancellationToken ct)
    {
        var state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
        var token = antiforgery.GetAndStoreTokens(context);
        var baseUrl = context.Request.Scheme + "://" + context.Request.Host.ToUriComponent() + context.Request.PathBase;
        var assets = baseUrl + "/Kladero.VeraTag.OrchardCore/";
        var icons = assets + "icons/";
        var settings = links.GetUriByAction(context, "Settings", "AdminPage", new { area = "Kladero.VeraTag.OrchardCore" }) ?? throw WireDecoder.Invalid("Could not generate the module settings route.");
        return new AdminConfig(page.ToString().ToLowerInvariant(), baseUrl + "/veratag/v1/admin/", "RequestVerificationToken",
            token.RequestToken ?? throw WireDecoder.Invalid("Missing request verification token."), Dashboard(state), settings, icons, assets,
            new AdminStatusIcons(icons + "l/circle-check-big.svg", icons + "l/circle-x.svg"),
            new AdminFormIcons(icons + "l/chevron-right.svg", icons + "l/server.svg", icons + "l/user-round.svg"),
            context.User.Identity?.Name ?? throw WireDecoder.Invalid("Missing current user."), assets + "logos/veratag/vera-tag-wordmark.svg", "Orchard Core", "module", "Module", UserLanguage());
    }
}
