namespace Kladero.VeraTag.OrchardCore.Persistence;

public sealed class TenantDocument
{
    public long Id { get; set; }
    public string StateJson { get; set; } = string.Empty;
    public long Revision { get; set; }
}
