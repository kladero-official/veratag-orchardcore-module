using System.Text;
using Kladero.VeraTag.OrchardCore.Core;

namespace Kladero.VeraTag.OrchardCore.Backend;

public static class BackendErrorDescriber
{
    public static (string? Status, string? Message) Envelope(BackendResponse response)
    {
        var decoded = WireDecoder.Decode(response.Body, WireDecoder.Object);
        if (decoded is not Result<JsonValue.Object>.Success success) return (null, null);
        var fields = success.Value.Values;
        return (fields.GetValueOrDefault("status") is JsonValue.Text status && !string.IsNullOrWhiteSpace(status.Value) ? status.Value.Trim() : null,
            fields.GetValueOrDefault("message") is JsonValue.Text message && !string.IsNullOrWhiteSpace(message.Value) ? message.Value.Trim() : null);
    }

    public static DomainError Describe(BackendResponse response, BackendOperation operation)
    {
        if (response.TransportFailure is { } transport) return new DomainError("transport_failure", transport, 502);
        var envelope = Envelope(response);
        var label = response.StatusCode == 0 ? "Unknown status" : $"{response.StatusCode} {response.StatusText}".Trim();
        var status = response.StatusCode is >= 400 and < 600 ? response.StatusCode : 502;
        if (operation is BackendOperation.Pull or BackendOperation.Renderer)
        {
            var detail = envelope.Message ?? Excerpt(response.Body);
            if (detail.Length == 0) detail = "Request failed with no further details.";
            return new DomainError("backend_failure", $"({label}) - {detail}", status);
        }
        return new DomainError("backend_failure", envelope.Message ?? $"Backend request failed ({label}).", status);
    }

    private static string Excerpt(byte[] bytes)
    {
        var body = Encoding.UTF8.GetString(bytes);
        var output = new StringBuilder(200);
        var inTag = false;
        foreach (var character in body)
        {
            if (character == '<') { inTag = true; continue; }
            if (character == '>') { inTag = false; continue; }
            if (inTag || char.IsControl(character)) continue;
            output.Append(character);
            if (output.Length == 200) break;
        }
        return output.ToString().Trim();
    }
}
