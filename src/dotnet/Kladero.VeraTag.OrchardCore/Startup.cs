using Kladero.VeraTag.OrchardCore.Admin;
using Kladero.VeraTag.OrchardCore.Backend;
using Kladero.VeraTag.OrchardCore.Frontend;
using Kladero.VeraTag.OrchardCore.Persistence;
using Kladero.VeraTag.OrchardCore.Synchronization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using OrchardCore.BackgroundTasks;
using OrchardCore.Data.Migration;
using OrchardCore.Modules;
using OrchardCore.Navigation;
using OrchardCore.Security.Permissions;
using YesSql.Indexes;

namespace Kladero.VeraTag.OrchardCore;

public sealed class Startup : StartupBase
{
    public override void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<StateRepository>();
        services.AddScoped<ProtectedSettings>();
        services.AddScoped<TenantMutationLock>();
        services.AddScoped<BackendClient>();
        services.AddScoped<CompatibilityService>();
        services.AddScoped<PullService>();
        services.AddScoped<PushService>();
        services.AddScoped<PushConfigurationService>();
        services.AddScoped<RendererReconciler>();
        services.AddScoped<ResetService>();
        services.AddScoped<RendererFileStore>();
        services.AddScoped<PublicOrigin>();
        services.AddScoped<DisclosureQuery>();
        services.AddScoped<AdminConfigFactory>();
        services.AddScoped<HostSetupService>();
        services.AddScoped<IPermissionProvider, Permissions>();
        services.AddScoped<INavigationProvider, AdminNavigation>();
        services.AddScoped<AdminIconFilter>();
        services.Configure<MvcOptions>(options => options.Filters.AddService<AdminIconFilter>());
        services.AddSingleton<IIndexProvider, StateIndexProvider>();
        services.AddScoped<IDataMigration, Migrations>();
        services.AddSingleton<IBackgroundTask, BackgroundSyncTask>();
        services.AddAntiforgery(options => options.HeaderName = "RequestVerificationToken");
        services.AddHttpClient("vera-tag").ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
    }

    public override void Configure(IApplicationBuilder app, IEndpointRouteBuilder routes, IServiceProvider serviceProvider)
    {
        app.UseMiddleware<FrontendInjectionMiddleware>();
    }
}
