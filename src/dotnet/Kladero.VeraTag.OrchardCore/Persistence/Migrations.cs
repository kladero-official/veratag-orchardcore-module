using OrchardCore.Data.Migration;
using YesSql.Sql;

namespace Kladero.VeraTag.OrchardCore.Persistence;

public sealed class Migrations : DataMigration
{
    public async Task<int> CreateAsync()
    {
        await SchemaBuilder.CreateMapIndexTableAsync<StateIndex>(table => table.Column<long>(nameof(StateIndex.Revision))).ConfigureAwait(false);
        return 1;
    }
}
