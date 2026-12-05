using Kladero.VeraTag.OrchardCore.Core;
using Kladero.VeraTag.OrchardCore.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Kladero.VeraTag.OrchardCore.Frontend;

[AllowAnonymous]
public sealed class RendererController(StateRepository repository, RendererFileStore files) : Controller
{
    [HttpGet("/veratag/v1/render-scripts/{version}/{fileName}")]
    public async Task<IActionResult> Get(string version, string fileName, CancellationToken ct)
    {
        var state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
        if (state.Snapshot is null || !state.RenderStatuses.TryGetValue(fileName, out var status) || status.CachedVersion != version || status.RequiredVersion != version || !status.LastFetchOk || !state.RenderDigests.TryGetValue(fileName, out var digest)) return NotFound();
        var required = new RenderRequirement(fileName, version);
        if (!state.Snapshot.Placements.Values.Any(placement => placement.RenderScript == required)) return NotFound();
        if (await files.ReadAsync(required, digest, ct).ConfigureAwait(false) is not Result<byte[]>.Success success) return NotFound();
        Response.Headers.XContentTypeOptions = "nosniff";
        var requestedDigest = Request.Query["v"];
        if (requestedDigest.Count > 1 || requestedDigest.Count == 1 && requestedDigest.ToString() != digest) return NotFound();
        Response.Headers.CacheControl = requestedDigest.Count == 1 ? "public, max-age=31536000, immutable" : "no-cache";
        return File(success.Value, "application/javascript");
    }
}
