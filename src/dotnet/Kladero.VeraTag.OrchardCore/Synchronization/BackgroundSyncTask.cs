using Kladero.VeraTag.OrchardCore.Core;
using Kladero.VeraTag.OrchardCore.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OrchardCore.BackgroundTasks;

namespace Kladero.VeraTag.OrchardCore.Synchronization;

[BackgroundTask(Title = "vera[tag] synchronization", Schedule = "* * * * *", Description = "Check persisted pull and renderer recovery due times.")]
public sealed class BackgroundSyncTask : IBackgroundTask
{
    public async Task DoWorkAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken)
    {
        var ct = cancellationToken;
        var repository = serviceProvider.GetRequiredService<StateRepository>();
        var mutationLock = serviceProvider.GetRequiredService<TenantMutationLock>();
        var time = serviceProvider.GetRequiredService<TimeProvider>();
        try
        {
            await mutationLock.RunAsync(async () =>
            {
                var now = time.GetUtcNow();
                var state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
                state = await repository.CommitAsync(state with { Heartbeat = now }, ct).ConfigureAwait(false);
                if (state.NextPull <= now)
                {
                    await serviceProvider.GetRequiredService<PullService>().RunLockedAsync(state, ct).ConfigureAwait(false);
                    state = await repository.ReadSettingsAsync(ct).ConfigureAwait(false);
                }
                if (state.NextRenderer <= now) await serviceProvider.GetRequiredService<RendererReconciler>().ReconcileLockedAsync(state, ct).ConfigureAwait(false);
                return true;
            }, ct).ConfigureAwait(false);
        }
        catch (DomainException error)
        {
            if (GeneratedBuildConfig.ErrorLoggingEnabled)
                serviceProvider.GetRequiredService<ILogger<BackgroundSyncTask>>().LogWarning("vera[tag] background operation failed: {Code}", error.Error.Code);
        }
    }
}
