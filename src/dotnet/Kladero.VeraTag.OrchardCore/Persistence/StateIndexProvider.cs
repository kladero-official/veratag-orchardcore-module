using YesSql.Indexes;

namespace Kladero.VeraTag.OrchardCore.Persistence;

public sealed class StateIndexProvider : IndexProvider<TenantDocument>
{
    public override void Describe(DescribeContext<TenantDocument> context) => context.For<StateIndex>().Map(document => new StateIndex { Revision = document.Revision });
}
