using System.Collections.Immutable;
using System.Data.Common;
using System.Text.Json;
using Kladero.VeraTag.OrchardCore.Core;
using YesSql;

namespace Kladero.VeraTag.OrchardCore.Persistence;

public sealed class StateRepository(ISession session, TimeProvider time)
{
    private static readonly JsonSerializerOptions DatabaseJson = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = false,
        UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
    };

    public async Task<TenantState> ReadSettingsAsync(CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var document = await session.Query<TenantDocument>().FirstOrDefaultAsync(ct).ConfigureAwait(false);
        return document is null ? TenantState.Fresh(time.GetUtcNow()) : Decode(document);
    }

    private static TenantState Decode(TenantDocument document)
    {
        var state = JsonSerializer.Deserialize<TenantState>(document.StateJson, DatabaseJson) ?? throw WireDecoder.Invalid("Missing stored state.");
        if (state.Revision != document.Revision || state.Revision < 0 || state.BatchId < 0 || state.History.IsDefault || state.NextContentId < 1 || state.NextIssueId < 1 || state.Snapshot is { } snapshot && snapshot.Pages.SelectMany(page => page.Content).Any(item => item.LocalId <= 0 || item.LocalId >= state.NextContentId || item.ReconciledIssues.IsDefault)) throw WireDecoder.Invalid("Invalid stored state.");
        return state;
    }

    public async Task<TenantState> CommitAsync(TenantState state, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var document = await session.Query<TenantDocument>().FirstOrDefaultAsync(ct).ConfigureAwait(false) ?? new TenantDocument();
        if (document.Revision != state.Revision) throw new DomainException(new DomainError("persistence_conflict", "Concurrent tenant update. Retry the request.", 409));
        var next = state with { Revision = checked(state.Revision + 1) };
        document.Revision = next.Revision;
        document.StateJson = JsonSerializer.Serialize(next, DatabaseJson);
        try
        {
            await session.SaveAsync(document).ConfigureAwait(false);
            await session.SaveChangesAsync(ct).ConfigureAwait(false);
            return next;
        }
        catch (DbException)
        {
            await session.CancelAsync().ConfigureAwait(false);
            throw new DomainException(new DomainError("persistence_failure", "The tenant data could not be committed.", 500));
        }
    }

    public async Task<ImmutableArray<RenderRequirement>> RequiredRenderersAsync(CancellationToken ct)
    {
        var state = await ReadSettingsAsync(ct).ConfigureAwait(false);
        return state.Snapshot is null ? [] : state.Snapshot.Placements.Values.Select(placement => placement.RenderScript).Distinct().OrderBy(item => item.FileName, StringComparer.Ordinal).ToImmutableArray();
    }

    public async Task<Page<PushLog>> ReadPushHistoryAsync(int page, int size, CancellationToken ct)
    {
        var state = await ReadSettingsAsync(ct).ConfigureAwait(false);
        return ContentOverview.Paginate(state.History.OrderByDescending(row => row.Id), page, size);
    }

    public async Task<Page<ContentOverviewItem>> QueryContentAsync(ContentQuery query, CancellationToken ct)
    {
        var state = await ReadSettingsAsync(ct).ConfigureAwait(false);
        return ContentOverview.Query(state.Snapshot, query);
    }
}
