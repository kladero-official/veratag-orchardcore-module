using Kladero.VeraTag.OrchardCore.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrchardCore.Admin;

namespace Kladero.VeraTag.OrchardCore.Admin;

public sealed class AdminPageController(IAuthorizationService authorization, AdminConfigFactory configuration) : Controller
{
    [Admin("vera-tag/general")]
    public Task<IActionResult> General(CancellationToken ct) => Shell(AdminPage.General, ct);
    [Admin("vera-tag/disclosures")]
    public Task<IActionResult> Content(CancellationToken ct) => Shell(AdminPage.Disclosures, ct);
    [Admin("vera-tag/synchronization")]
    public Task<IActionResult> Synchronization(CancellationToken ct) => Shell(AdminPage.Synchronization, ct);
    [Admin("vera-tag/settings")]
    public Task<IActionResult> Settings(CancellationToken ct) => Shell(AdminPage.Settings, ct);

    private async Task<IActionResult> Shell(AdminPage page, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        if (User.Identity?.IsAuthenticated != true) return Unauthorized();
        if (!await authorization.AuthorizeAsync(User, Permissions.Manage).ConfigureAwait(false)) return Forbid();
        Response.Headers.CacheControl = "no-store";
        var frame = Url.Action("Frame", "AdminPage", new { area = "Kladero.VeraTag.OrchardCore", page = page.ToString().ToLowerInvariant() }) ?? throw WireDecoder.Invalid("Could not generate the admin frame route.");
        return View("Shell", frame);
    }

    [HttpGet("/veratag/v1/admin-frame/{page}")]
    public async Task<IActionResult> Frame(string page, CancellationToken ct)
    {
        if (User.Identity?.IsAuthenticated != true) return Unauthorized();
        if (!await authorization.AuthorizeAsync(User, Permissions.Manage).ConfigureAwait(false)) return Forbid();
        var selected = page switch { "general" => AdminPage.General, "disclosures" => AdminPage.Disclosures, "synchronization" => AdminPage.Synchronization, "settings" => AdminPage.Settings, _ => (AdminPage?)null };
        if (selected is null) return NotFound();
        var config = await configuration.CreateAsync(selected.Value, HttpContext, ct).ConfigureAwait(false);
        var nonce = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24));
        Response.Headers.CacheControl = "no-store";
        Response.Headers.ContentSecurityPolicy = $"default-src 'self'; script-src 'self' 'nonce-{nonce}'; style-src 'self' 'unsafe-inline'; img-src 'self' https: data:; font-src 'self'; connect-src 'self'; frame-ancestors 'self'; base-uri 'self'; object-src 'none'";
        return View("Frame", new AdminFrame(config, nonce));
    }
}
