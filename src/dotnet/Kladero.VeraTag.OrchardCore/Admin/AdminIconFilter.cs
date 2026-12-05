using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using OrchardCore.Admin;
using OrchardCore.ResourceManagement;

namespace Kladero.VeraTag.OrchardCore.Admin;

public sealed class AdminIconFilter(IResourceManager resources) : IAsyncResultFilter
{
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if (context.Result is ViewResult && AdminAttribute.IsApplied(context.HttpContext))
        {
            var url = $"{context.HttpContext.Request.PathBase}/Kladero.VeraTag.OrchardCore/host/menu-icon.css";
            resources.RegisterUrl("stylesheet", url, url);
        }
        await next().ConfigureAwait(false);
    }
}
