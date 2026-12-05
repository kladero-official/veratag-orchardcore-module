using System.Collections.Immutable;
using System.Globalization;
using System.Text.RegularExpressions;
using Kladero.VeraTag.OrchardCore.Backend;
using Kladero.VeraTag.OrchardCore.Core;
using Kladero.VeraTag.OrchardCore.Frontend;
using Kladero.VeraTag.OrchardCore.Persistence;
using Kladero.VeraTag.OrchardCore.Synchronization;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Kladero.VeraTag.OrchardCore.Admin;

[AllowAnonymous]
[IgnoreAntiforgeryToken]
[Route("/veratag/v1/admin")]
public sealed partial class AdminBridgeController(IAuthorizationService authorization, IAntiforgery antiforgery, StateRepository repository, ProtectedSettings credentials, TenantMutationLock mutationLock, CompatibilityService compatibility, PullService pull, PushConfigurationService push, RendererReconciler renderers, ResetService reset, HostSetupService setup, PublicOrigin origin, BackendClient backend, TimeProvider time) : Controller
{
    [HttpGet("settings")]
    public Task<IActionResult> Settings(CancellationToken ct) => Run(async () => await SettingsResponse(await repository.ReadSettingsAsync(ct).ConfigureAwait(false), ct).ConfigureAwait(false), ct);

    [HttpPost("settings")]
    public Task<IActionResult> UpdateSettings(CancellationToken ct) => Run(async () => await mutationLock.RunAsync(async () =>
    {
        var data = await Body(ct).ConfigureAwait(false);
        var state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
        var changed = false;
        if (WireDecoder.Optional(data, "apiKey") is { } keyValue)
        {
            var key = WireDecoder.Text(keyValue).Trim();
            if (WireDecoder.Require(credentials.Read(state.ProtectedApiKey)) != key)
            {
                changed = true;
                state = state with { ProtectedApiKey = credentials.Protect(key), Attempt = TenantState.Fresh(time.GetUtcNow()).Attempt };
            }
        }
        if (changed)
        {
            state = await repository.CommitAsync(state, ct).ConfigureAwait(false);
            await pull.RunLockedAsync(state, ct).ConfigureAwait(false);
            state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
        }
        return await SettingsResponse(state, ct).ConfigureAwait(false);
    }, ct).ConfigureAwait(false), ct);

    [HttpGet("visitor-disclosure-language-settings")]
    public Task<IActionResult> ReadLanguage(CancellationToken ct) => Run(async () => (await repository.ReadSettingsAsync(ct).ConfigureAwait(false)).Language, ct);

    [HttpPut("visitor-disclosure-language-settings")]
    public Task<IActionResult> Language(CancellationToken ct) => Run(async () => await mutationLock.RunAsync(async () =>
    {
        var language = WireDecoder.DecodeLanguage(await Body(ct).ConfigureAwait(false));
        var state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
        var key = WireDecoder.Require(credentials.Read(state.ProtectedApiKey));
        var response = await backend.SendAsync(BackendOperation.Language, key, new BackendRequest(WireJson.Encode(new { language.PreferredMode, language.FallbackLanguageBcp47 })), state, ct).ConfigureAwait(false);
        if (!response.Ok) throw new DomainException(BackendErrorDescriber.Describe(response, BackendOperation.Language));
        var updated = WireDecoder.Require(WireDecoder.Decode(response.Body, WireDecoder.DecodeLanguage));
        await repository.CommitAsync(state with { Language = updated }, ct).ConfigureAwait(false);
        return updated;
    }, ct).ConfigureAwait(false), ct);

    [HttpPost("host-setup")]
    public Task<IActionResult> HostSetup(CancellationToken ct) => Run(() => mutationLock.RunAsync(() => setup.ApplyAsync(ct), ct), ct);

    [HttpGet("verification-file")]
    public Task<IActionResult> Verification(CancellationToken ct) => Run(async () => await VerificationResponse(await repository.ReadSettingsAsync(ct).ConfigureAwait(false), ct).ConfigureAwait(false), ct);

    [HttpPost("verification-file")]
    public Task<IActionResult> ConfigureVerification(CancellationToken ct) => Run(async () => await mutationLock.RunAsync(async () =>
    {
        var token = WireDecoder.Text(WireDecoder.Field(await Body(ct).ConfigureAwait(false), "verificationFileToken")).Trim();
        if (token.Length == 0) throw new DomainException(new DomainError("veratag_settings_invalid_verification_file_token", "verificationFileToken must not be empty.", 400));
        if (!VerificationToken().IsMatch(token)) throw new DomainException(new DomainError("veratag_settings_invalid_verification_file_token_format", "verificationFileToken may only contain letters, numbers, underscores, and dashes.", 400));
        var state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
        if (state.VerificationToken.Length > 0 && state.VerificationToken != token) throw new DomainException(new DomainError("veratag_settings_verification_file_already_exists", "An existing verification file must be removed before configuring a new one.", 409));
        await origin.GetAsync(ct).ConfigureAwait(false);
        state = await repository.CommitAsync(state with { VerificationToken = token }, ct).ConfigureAwait(false);
        return await VerificationResponse(state, ct).ConfigureAwait(false);
    }, ct).ConfigureAwait(false), ct);

    [HttpDelete("verification-file")]
    public Task<IActionResult> RemoveVerification(CancellationToken ct) => Run(async () => await mutationLock.RunAsync(async () =>
    {
        var state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
        state = await repository.CommitAsync(state with { VerificationToken = "" }, ct).ConfigureAwait(false);
        return await VerificationResponse(state, ct).ConfigureAwait(false);
    }, ct).ConfigureAwait(false), ct);

    [HttpPost("pull-synchronization/run")]
    public Task<IActionResult> PullNow(CancellationToken ct) => Run(() => pull.RunAsync(ct), ct);

    [HttpGet("pull-synchronization/status")]
    public Task<IActionResult> PullStatus(CancellationToken ct) => Run(async () => await mutationLock.RunAsync(async () =>
    {
        var state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
        if (state.NextPull <= time.GetUtcNow()) await pull.RunLockedAsync(state, ct).ConfigureAwait(false);
        var status = PullService.Status(await repository.ReadSettingsAsync(ct).ConfigureAwait(false));
        return new PullRun(status.EntryCount, status.LastPullSynchronizationStatus, status.NextPullSynchronizationAt, status.StoredContentCount, status.StoredContentSynchronizedAt, null, "Pull synchronization status loaded successfully.", true);
    }, ct).ConfigureAwait(false), ct);

    [HttpGet("raw-disclosures")]
    public Task<IActionResult> RawDisclosures(CancellationToken ct) => Run(async () =>
    {
        var state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
        var snapshot = state.Snapshot ?? PullSnapshot.Empty();
        EmbeddedPush? pushStatus = null;
        return new
        {
            channelDetails = new { snapshot.ChannelDetails.DisplayName, snapshot.ChannelDetails.Paths, pushApiStatus = pushStatus },
            configurations = snapshot.Configurations.ToImmutableDictionary(pair => pair.Key, pair => new
            {
                pair.Value.Name,
                pair.Value.Issues,
                pair.Value.PlacementRefs,
                slots = pair.Value.Slots.ToImmutableDictionary(slot => slot.Key, slot => slot.Value.ToImmutableDictionary(language => language.Key, language => language.Value.ToWireValue(), StringComparer.Ordinal), StringComparer.Ordinal),
            }, StringComparer.Ordinal),
            snapshot.Placements,
            snapshot.TextTemplates,
            pages = snapshot.Pages.Select(page => new
            {
                page.PageUrl,
                content = page.Content.Select(item => new
                {
                    item.ContentId,
                    item.ContentType,
                    item.ContentHtmlTag,
                    item.ContentDisplay,
                    item.DisclosureType,
                    item.ConfigurationRef,
                    shouldBeDisclosed = item.ConfigurationRef is null ? (bool?)null : item.ShouldBeDisclosed == true,
                    issues = item.ReconciledIssues,
                }),
            }),
        };
    }, ct);

    [HttpGet("content-overview")]
    public Task<IActionResult> Overview(CancellationToken ct) => Run(() => repository.QueryContentAsync(ContentQuery(), ct), ct);

    [HttpGet("content-overview/page-urls")]
    public Task<IActionResult> PageUrls(CancellationToken ct) => Run(async () =>
    {
        var state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
        var rows = state.Snapshot?.Pages ?? [];
        return new { pageUrls = rows.Where(row => !row.Content.IsEmpty).GroupBy(row => row.PageUrl, StringComparer.Ordinal).OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => new { pageUrl = group.Key, contentCount = group.Sum(row => row.Content.Length) }) };
    }, ct);

    [HttpGet("render-script-sync/status")]
    public Task<IActionResult> RenderStatus(CancellationToken ct) => Run(async () => await renderers.StatusAsync(await repository.ReadSettingsAsync(ct).ConfigureAwait(false), ct).ConfigureAwait(false), ct);
    [HttpPost("render-script-sync/pull")]
    public Task<IActionResult> RenderNow(CancellationToken ct) => Run(() => renderers.ReconcileAsync(ct), ct);
    [HttpGet("push-api")]
    public Task<IActionResult> PushStatus(CancellationToken ct) => Run(async () => await push.StatusAsync(await repository.ReadSettingsAsync(ct).ConfigureAwait(false), ct).ConfigureAwait(false), ct);
    [HttpPut("push-api")]
    public Task<IActionResult> ConfigurePush(CancellationToken ct) => Run(() => push.ConfigureAsync(ct), ct);
    [HttpPatch("push-api/enabled")]
    public Task<IActionResult> EnablePush(CancellationToken ct) => Run(async () =>
    {
        var data = await Body(ct).ConfigureAwait(false);
        if (WireDecoder.Optional(data, "enabled") is not JsonValue.Boolean enabled)
            throw new DomainException(new DomainError("veratag_push_api_invalid_enabled", "enabled must be a boolean.", 400));
        return await push.SetEnabledAsync(enabled.Value, ct).ConfigureAwait(false);
    }, ct);
    [HttpDelete("push-api")]
    public Task<IActionResult> RemovePush(CancellationToken ct) => Run(() => push.RemoveAsync(ct), ct);
    [HttpGet("push-api/recent")]
    public Task<IActionResult> PushHistory(CancellationToken ct) => Run(() => repository.ReadPushHistoryAsync(PageNumber(), PageSize(5, 200), ct), ct);
    [HttpPost("unregister-from-channel")]
    public Task<IActionResult> RemoveConnection(CancellationToken ct) => Run(() => reset.RemoveConnectionAsync(ct), ct);

    private async Task<IActionResult> Run<T>(Func<Task<T>> action, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        Response.Headers.CacheControl = "no-store";
        if (User.Identity?.IsAuthenticated != true) return Error(401, "authentication_required", "Sign in to manage vera[tag].");
        if (!await authorization.AuthorizeAsync(User, Permissions.Manage).ConfigureAwait(false)) return Error(403, "permission_required", "You do not have permission to manage vera[tag].");
        try
        {
            if (!Request.Headers.ContainsKey("RequestVerificationToken")) return Error(403, "invalid_request_token", "Request verification failed.");
            await antiforgery.ValidateRequestAsync(HttpContext).ConfigureAwait(false);
            var result = await action().ConfigureAwait(false);
            return JsonResponse(result, result is PullRun { Ok: false } ? 500 : 200);
        }
        catch (AntiforgeryValidationException) { return Error(403, "invalid_request_token", "Request verification failed."); }
        catch (DomainException error) { return Error(error.Error.Status, error.Error.Code, error.Error.Message); }
    }

    private async Task<JsonValue.Object> Body(CancellationToken ct)
    {
        using var buffer = new MemoryStream();
        await Request.Body.CopyToAsync(buffer, ct).ConfigureAwait(false);
        return WireDecoder.Require(WireDecoder.Decode(buffer.ToArray(), WireDecoder.Object));
    }

    private async Task<object> SettingsResponse(TenantState state, CancellationToken ct)
    {
        var key = WireDecoder.Require(credentials.Read(state.ProtectedApiKey));
        return new
        {
            apiKey = key,
            channelDashboardUrl = AdminConfigFactory.Dashboard(state),
            channelDisplayName = state.Snapshot?.ChannelDetails.DisplayName ?? "",
            channelVisitorDisclosureLanguageSettings = state.Language,
            compatibility = await compatibility.CheckAsync(state, ct).ConfigureAwait(false),
            hasConnectedSuccessfullyAtLeastOnce = state.HasConnected,
            hostSetup = await setup.CheckAsync(ct).ConfigureAwait(false),
            lastPullSynchronizationStatus = state.Attempt,
            veratagDashboardBaseUrl = GeneratedBuildConfig.DashboardBaseUrl,
        };
    }

    private async Task<object> VerificationResponse(TenantState state, CancellationToken ct)
    {
        var token = state.VerificationToken;
        var exists = token.Length > 0;
        var url = exists ? new Uri(await origin.GetAsync(ct).ConfigureAwait(false), $"/.well-known/veratag-verify-{token}.txt").AbsoluteUri : "";
        return new { verificationFile = new { exists, token, url } };
    }

    private ContentQuery ContentQuery()
    {
        var query = Request.Query;
        var sort = query["sortBy"].ToString();
        var direction = string.Equals(query["sortDir"].ToString(), "asc", StringComparison.OrdinalIgnoreCase) ? "asc" : "desc";
        var disclosed = query["isDisclosed"].ToString();
        bool? flag = disclosed switch { "" => null, "true" => true, "false" => false, _ => throw WireDecoder.Invalid("Invalid isDisclosed filter.") };
        return new ContentQuery(query["searchText"].ToString().Trim(), query["contentType[]"].OfType<string>().ToImmutableArray(), query["disclosureType[]"].OfType<string>().ToImmutableArray(), query["pageUrl[]"].OfType<string>().ToImmutableArray(), flag, query["issueImpact[]"].OfType<string>().ToImmutableArray(), sort is "CONTENT_TYPE" or "DISCLOSURE_TYPE" or "PAGE_URL" ? sort : "ADDED_ORDER", direction, PageNumber(), PageSize(15, 100));
    }
    private int PageNumber() => Number("pageNumber", 1, int.MaxValue);
    private int PageSize(int initial, int maximum) => Number("pageSize", initial, maximum);
    private int Number(string name, int initial, int maximum)
    {
        var value = Request.Query[name].ToString();
        if (value.Length == 0) return initial;
        if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)) throw WireDecoder.Invalid($"Invalid {name}.");
        return number < 1 ? initial : Math.Min(number, maximum);
    }
    private IActionResult Error(int status, string code, string message) => JsonResponse(new { code, message, data = new { status } }, status);
    private static ContentResult JsonResponse<T>(T value, int status) => new() { StatusCode = status, ContentType = "application/json; charset=utf-8", Content = WireJson.Text(value) };
    [GeneratedRegex("^[A-Za-z0-9_-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex VerificationToken();
}
