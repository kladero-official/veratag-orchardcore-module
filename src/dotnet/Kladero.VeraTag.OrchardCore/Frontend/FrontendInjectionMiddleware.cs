using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using Kladero.VeraTag.OrchardCore.Core;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using OrchardCore.Admin;

namespace Kladero.VeraTag.OrchardCore.Frontend;

public sealed class FrontendInjectionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, PublicOrigin origin, DisclosureQuery disclosures, RendererFileStore renderers, ILogger<FrontendInjectionMiddleware> logger)
    {
        if (!HttpMethods.IsGet(context.Request.Method) || context.Request.Headers.ContainsKey("Range") || AdminAttribute.IsApplied(context) || context.Request.Path.StartsWithSegments("/veratag", StringComparison.OrdinalIgnoreCase) || context.Request.Path.StartsWithSegments("/.well-known", StringComparison.OrdinalIgnoreCase)) { await next(context).ConfigureAwait(false); return; }
        var original = context.Response.Body;
        using var buffer = new MemoryStream();
        context.Response.Body = buffer;
        try
        {
            await next(context).ConfigureAwait(false);
            var response = context.Response;
            if (response.StatusCode != 200 || response.HasStarted || response.Headers.ContainsKey("Content-Encoding") || response.ContentType is not { } mediaType || !mediaType.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) || buffer.Length > 8 * 1_048_576)
            {
                buffer.Position = 0;
                await buffer.CopyToAsync(original, context.RequestAborted).ConfigureAwait(false);
                return;
            }
            var ct = context.RequestAborted;
            var html = Encoding.UTF8.GetString(buffer.ToArray());
            var tags = HtmlInsertion.FindClosingTags(html);
            if (tags.Head < 0 || tags.Body <= tags.Head || html.Contains("id=\"disclosure-data\"", StringComparison.Ordinal)) { buffer.Position = 0; await buffer.CopyToAsync(original, ct).ConfigureAwait(false); return; }
            try
            {
                var page = WireDecoder.Require(PageMatcher.Resolve(await origin.GetAsync(ct).ConfigureAwait(false), context.Request.PathBase + context.Request.Path + context.Request.QueryString));
                var data = await disclosures.LoadAsync(page, context.Request.Headers.AcceptLanguage.ToString(), CultureInfo.CurrentUICulture.Name, ct).ConfigureAwait(false);
                if (!data.Payload.ContentRecords.IsEmpty)
                {
                    var scriptTags = new StringBuilder();
                    foreach (var url in await renderers.ActiveUrlsAsync(data.Renderers, context.Request.PathBase, ct).ConfigureAwait(false))
                        scriptTags.Append("<script src=\"").Append(HtmlEncoder.Default.Encode(url)).Append("\" defer></script>");
                    html = html.Insert(tags.Body, scriptTags.ToString()).Insert(tags.Head, "<script type=\"application/json\" id=\"disclosure-data\">" + WireJson.Text(data.Payload) + "</script>");
                    response.Headers.CacheControl = "private, no-store";
                    response.Headers.Remove("ETag");
                    response.Headers.Remove("Last-Modified");
                    var bytes = Encoding.UTF8.GetBytes(html);
                    response.ContentLength = bytes.Length;
                    await original.WriteAsync(bytes, ct).ConfigureAwait(false);
                    return;
                }
            }
            catch (DomainException error)
            {
                if (GeneratedBuildConfig.ErrorLoggingEnabled) logger.LogWarning("vera[tag] disclosure delivery skipped: {Code}", error.Error.Code);
            }
            buffer.Position = 0;
            await buffer.CopyToAsync(original, context.RequestAborted).ConfigureAwait(false);
        }
        finally { context.Response.Body = original; }
    }
}
