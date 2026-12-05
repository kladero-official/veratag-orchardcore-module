using Kladero.VeraTag.OrchardCore.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kladero.VeraTag.OrchardCore.Frontend;

[AllowAnonymous]
public sealed class VerificationController(StateRepository repository) : Controller
{
    [HttpGet("/.well-known/veratag-verify-{token}.txt")]
    public async Task<IActionResult> Get(string token, CancellationToken ct)
    {
        var state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
        if (state.VerificationToken.Length == 0 || !string.Equals(state.VerificationToken, token, StringComparison.Ordinal)) return NotFound();
        Response.Headers.CacheControl = "no-store";
        Response.Headers.XContentTypeOptions = "nosniff";
        return Content(token, "text/plain; charset=utf-8", System.Text.Encoding.UTF8);
    }
}
