namespace Kladero.VeraTag.OrchardCore.Backend;

public sealed record BackendResponse(int StatusCode, string StatusText, byte[] Body, string? TransportFailure)
{
    public bool Ok => StatusCode is >= 200 and < 300 && TransportFailure is null;
}
