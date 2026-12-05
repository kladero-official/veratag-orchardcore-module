using YesSql.Indexes;

namespace Kladero.VeraTag.OrchardCore.Persistence;

public sealed class StateIndex : MapIndex
{
    public long Revision { get; set; }
}
