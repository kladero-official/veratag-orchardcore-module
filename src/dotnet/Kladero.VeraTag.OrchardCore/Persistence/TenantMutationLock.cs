using Kladero.VeraTag.OrchardCore.Core;
using OrchardCore.Environment.Shell;
using OrchardCore.Locking.Distributed;

namespace Kladero.VeraTag.OrchardCore.Persistence;

public sealed class TenantMutationLock(IDistributedLock distributedLock, ShellSettings tenant)
{
    public async Task<T> RunAsync<T>(Func<Task<T>> action, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var (locker, locked) = await distributedLock.TryAcquireLockAsync($"veratag:{tenant.Name}:mutation", TimeSpan.FromSeconds(15), TimeSpan.FromMinutes(10)).ConfigureAwait(false);
        if (!locked) throw new DomainException(new DomainError("tenant_busy", "Another synchronization is in progress. Retry shortly.", 409));
        await using (locker)
        {
            ct.ThrowIfCancellationRequested();
            return await action().ConfigureAwait(false);
        }
    }
}
