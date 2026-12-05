using System.Net.Http.Headers;
using Kladero.VeraTag.OrchardCore.Core;
using Kladero.VeraTag.OrchardCore.Persistence;

namespace Kladero.VeraTag.OrchardCore.Backend;

public sealed class BackendClient(IHttpClientFactory factory
    )
{
    public async Task<BackendResponse> SendAsync(BackendOperation operation, string key, BackendRequest request, TenantState state, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(key)) return new BackendResponse(0, "", [], "Missing Pull Synchronization API Key.");
        var (method, path) = operation switch
        {
            BackendOperation.Pull => (HttpMethod.Get, "pull-synchronization"),
            BackendOperation.Renderer => (HttpMethod.Get, "render-script?version=" + Uri.EscapeDataString(request.Version ?? throw WireDecoder.Invalid("Missing render script version."))),
            BackendOperation.PushStatus => (HttpMethod.Get, "push-api"),
            BackendOperation.PushConfigure => (HttpMethod.Put, "push-api"),
            BackendOperation.PushEnable => (HttpMethod.Patch, "push-api/enabled"),
            BackendOperation.PushRemove => (HttpMethod.Delete, "push-api"),
            BackendOperation.Language => (HttpMethod.Put, "visitor-disclosure-language-settings"),
            _ => throw new InvalidOperationException("Unknown backend operation."),
        };
        var origin = new Uri(GeneratedBuildConfig.BackendBaseUrl, UriKind.Absolute);
        var url = new Uri(GeneratedBuildConfig.BackendBaseUrl + "/cms-integrations/" + path, UriKind.Absolute);
        if (url.Scheme != Uri.UriSchemeHttps || url.Host != origin.Host || url.Port != origin.Port || url.UserInfo.Length != 0 || !url.AbsolutePath.StartsWith(origin.AbsolutePath + "/cms-integrations/", StringComparison.Ordinal)) throw WireDecoder.Invalid("Backend endpoint is outside the configured allowlist.");
        using var message = new HttpRequestMessage(method, url);
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        message.Headers.Add("X-Cms-Plugin-Channel-Type", "channel:type:cms:orchardcore");
        message.Headers.Add("X-Cms-Plugin-Version", GeneratedBuildConfig.Version);
        if (request.Body is { } body)
        {
            message.Content = new ByteArrayContent(body);
            message.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        }
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        try
        {
            using var client = factory.CreateClient("vera-tag");
            using var response = await client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);
            var max = operation == BackendOperation.Renderer ? 1_048_576 : 32 * 1_048_576;
            if (response.Content.Headers.ContentLength > max) return new BackendResponse((int)response.StatusCode, response.ReasonPhrase ?? "", [], "Backend response exceeds the allowed size.");
            var stream = await response.Content.ReadAsStreamAsync(timeout.Token).ConfigureAwait(false);
            await using var disposal = stream.ConfigureAwait(false);
            using var output = new MemoryStream();
            var buffer = new byte[8192];
            int read;
            while ((read = await stream.ReadAsync(buffer, timeout.Token).ConfigureAwait(false)) > 0)
            {
                if (output.Length + read > max) return new BackendResponse((int)response.StatusCode, response.ReasonPhrase ?? "", [], "Backend response exceeds the allowed size.");
                await output.WriteAsync(buffer.AsMemory(0, read), timeout.Token).ConfigureAwait(false);
            }
            return new BackendResponse((int)response.StatusCode, response.ReasonPhrase ?? "", output.ToArray(), null);
        }
        catch (HttpRequestException) { return new BackendResponse(0, "", [], "The backend HTTP connection failed."); }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested) { return new BackendResponse(0, "", [], "The backend HTTP request timed out."); }
    }
}
