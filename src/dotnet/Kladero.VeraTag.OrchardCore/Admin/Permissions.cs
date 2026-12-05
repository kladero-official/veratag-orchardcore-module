using OrchardCore.Security.Permissions;

namespace Kladero.VeraTag.OrchardCore.Admin;

public sealed class Permissions : IPermissionProvider
{
    public static readonly Permission Manage = new("ManageVeraTag", "Manage vera[tag] disclosures and synchronization");
    public Task<IEnumerable<Permission>> GetPermissionsAsync() => Task.FromResult<IEnumerable<Permission>>([Manage]);
    public IEnumerable<PermissionStereotype> GetDefaultStereotypes() => [new PermissionStereotype { Name = "Administrator", Permissions = [Manage] }];
}
