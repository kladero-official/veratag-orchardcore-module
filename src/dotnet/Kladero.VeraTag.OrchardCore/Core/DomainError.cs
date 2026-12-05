namespace Kladero.VeraTag.OrchardCore.Core;

public sealed record DomainError(string Code, string Message, int Status);
