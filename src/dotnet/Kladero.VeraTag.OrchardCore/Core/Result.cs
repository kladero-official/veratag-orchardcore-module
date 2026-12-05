namespace Kladero.VeraTag.OrchardCore.Core;

public abstract record Result<T>
{
    private Result() { }
    public sealed record Success(T Value) : Result<T>;
    public sealed record Failure(DomainError Error) : Result<T>;
}
