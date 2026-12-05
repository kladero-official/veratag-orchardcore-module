using System.Security.Cryptography;
using System.Text;
using Kladero.VeraTag.OrchardCore.Core;
using Kladero.VeraTag.OrchardCore.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Kladero.VeraTag.OrchardCore.Synchronization;

[AllowAnonymous]
public sealed class PushController(StateRepository repository, ProtectedSettings credentials, TenantMutationLock mutationLock, PushService push, RendererReconciler renderers, ILogger<PushController> logger) : Controller
{
    [HttpPost("/veratag/v1/push-api/receive")]
    [IgnoreAntiforgeryToken]
    [RequestSizeLimit(33_554_432)]
    public async Task<IActionResult> Receive(CancellationToken ct)
    {
        try
        {
            var initial = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
            if (AuthorizePush(initial) is { } rejected) return rejected;
            return await mutationLock.RunAsync(async () =>
            {
                var state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
                if (AuthorizePush(state) is { } rejectedAfterLock) return rejectedAfterLock;
                using var buffer = new MemoryStream();
                await Request.Body.CopyToAsync(buffer, ct).ConfigureAwait(false);
                var decoded = WireDecoder.DecodePush(buffer.ToArray());
                if (decoded is Result<PushInstruction>.Failure failure)
                    return failure.Error.Code == "veratag_push_api_invalid_instruction"
                        ? Error(400, failure.Error.Code, failure.Error.Message)
                        : Error(400, "veratag_push_api_invalid_payload", "Push payload must contain string instruction and object data.");
                var instruction = WireDecoder.Require(decoded);
                PushApplied? applied = null;
                try
                {
                    applied = await push.ApplyAsync(state, instruction, ct).ConfigureAwait(false);
                    if (instruction.Instruction != "CHANNEL_DELETE")
                        await renderers.ReconcileLockedAsync(await repository.ReadSettingsAsync(ct).ConfigureAwait(false), ct).ConfigureAwait(false);
                    return JsonResponse(new { ok = true, instruction = applied.Instruction, @ref = applied.Ref }, 200);
                }
                catch (DomainException error)
                {
                    if (applied is not null)
                    {
                        if (GeneratedBuildConfig.ErrorLoggingEnabled) logger.LogWarning("Post-commit renderer reconciliation failed: {Code}", error.Error.Code);
                        return JsonResponse(new { ok = true, instruction = applied.Instruction, @ref = applied.Ref }, 200);
                    }
                    var current = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
                    await repository.CommitAsync(push.Log(current, instruction, false, error.Error.Message), ct).ConfigureAwait(false);
                    return JsonResponse(new { ok = false, instruction = instruction.Instruction, @ref = PushService.Reference(instruction), message = error.Error.Message }, error.Error.Status);
                }
            }, ct).ConfigureAwait(false);
        }
        catch (DomainException error)
        {
            return Error(error.Error.Status, error.Error.Code, error.Error.Message);
        }
    }

    private IActionResult? AuthorizePush(TenantState state)
    {
        if (!state.PushEnabled) return Error(403, "veratag_push_api_disabled", "Push API receiving is disabled.");
        var headers = Request.Headers.Authorization;
        var header = headers.ToString().Trim();
        var secret = WireDecoder.Require(credentials.Read(state.ProtectedPushSecret));
        if (headers.Count != 1 || secret.Length == 0 || header.Length <= 6 || !header.StartsWith("Bearer", StringComparison.OrdinalIgnoreCase) || !char.IsWhiteSpace(header[6]) || header.Contains(',', StringComparison.Ordinal) || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(header[7..].Trim()), Encoding.UTF8.GetBytes(secret)))
            return Error(401, "veratag_push_api_unauthorized", "Invalid push API credential.");
        return null;
    }

    private IActionResult Error(int status, string code, string message) => JsonResponse(new { code, message, data = new { status } }, status);
    private IActionResult JsonResponse<T>(T value, int status)
    {
        Response.Headers.CacheControl = "no-store";
        return new ContentResult { StatusCode = status, ContentType = "application/json; charset=utf-8", Content = WireJson.Text(value) };
    }
}
