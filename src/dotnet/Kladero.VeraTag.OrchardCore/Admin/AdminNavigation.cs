using Microsoft.Extensions.Localization;
using OrchardCore.Navigation;

namespace Kladero.VeraTag.OrchardCore.Admin;

public sealed class AdminNavigation(IStringLocalizer<AdminNavigation> localizer) : AdminNavigationProvider
{
    protected override ValueTask BuildAsync(NavigationBuilder builder)
    {
        builder.Add(localizer["vera[tag]"], "10", parent => parent
            .AddClass("icon-class-veratag-menu-mark")
            .Id("veratag")
            .Permission(Permissions.Manage)
            .Add(localizer["General"], "1", item => item.Action("General", "AdminPage", new { area = "Kladero.VeraTag.OrchardCore" }).Permission(Permissions.Manage))
            .Add(localizer["Content"], "2", item => item.Action("Content", "AdminPage", new { area = "Kladero.VeraTag.OrchardCore" }).Permission(Permissions.Manage))
            .Add(localizer["Synchronization"], "3", item => item.Action("Synchronization", "AdminPage", new { area = "Kladero.VeraTag.OrchardCore" }).Permission(Permissions.Manage))
            .Add(localizer["Settings"], "4", item => item.Action("Settings", "AdminPage", new { area = "Kladero.VeraTag.OrchardCore" }).Permission(Permissions.Manage)));
        return ValueTask.CompletedTask;
    }
}
