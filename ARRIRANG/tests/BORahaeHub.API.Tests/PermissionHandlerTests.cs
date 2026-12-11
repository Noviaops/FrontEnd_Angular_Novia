using System.Security.Claims;
using BORahaeHub.API.Authorization;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace BORahaeHub.API.Tests;

public sealed class PermissionHandlerTests
{
    [Fact]
    public async Task Admin_has_every_permission_without_individual_permission_claims()
    {
        var context = await AuthorizeAsync("Admin", null, "privileges.manage");

        Assert.True(context.HasSucceeded);
    }

    [Fact]
    public async Task Editor_is_granted_an_explicit_write_permission()
    {
        var context = await AuthorizeAsync("Editor", "products.create", "products.create");

        Assert.True(context.HasSucceeded);
    }

    [Fact]
    public async Task Viewer_is_denied_a_write_permission()
    {
        var context = await AuthorizeAsync("Viewer", "products.view", "products.delete");

        Assert.False(context.HasSucceeded);
    }

    [Fact]
    public async Task Viewer_can_create_sales_without_other_write_permissions()
    {
        var purchaseContext = await AuthorizeAsync("Viewer", "sales.create", "sales.create");
        var productContext = await AuthorizeAsync("Viewer", "sales.create", "products.create");

        Assert.True(purchaseContext.HasSucceeded);
        Assert.False(productContext.HasSucceeded);
    }

    [Fact]
    public void Viewer_default_permissions_exclude_administration_modules()
    {
        Assert.Contains("dashboard.view", PermissionCatalog.Viewer);
        Assert.Contains("products.view", PermissionCatalog.Viewer);
        Assert.Contains("sales.view", PermissionCatalog.Viewer);
        Assert.Contains("sales.create", PermissionCatalog.Viewer);
        Assert.DoesNotContain("users.view", PermissionCatalog.Viewer);
        Assert.DoesNotContain("menus.view", PermissionCatalog.Viewer);
        Assert.DoesNotContain("privileges.view", PermissionCatalog.Viewer);
    }

    [Fact]
    public void Built_in_viewer_permission_sets_are_migrated_without_overwriting_custom_roles()
    {
        var legacyDefaults = PermissionCatalog.All.Keys
            .Where(key => key.EndsWith(".view", StringComparison.Ordinal));
        var previousDefaults = PermissionCatalog.Viewer.Where(key => key != "sales.create");

        Assert.True(PermissionCatalog.IsKnownDefaultViewerPermissionSet(legacyDefaults));
        Assert.True(PermissionCatalog.IsKnownDefaultViewerPermissionSet(previousDefaults));
        Assert.False(PermissionCatalog.IsKnownDefaultViewerPermissionSet(previousDefaults.Append("products.create")));
        Assert.False(PermissionCatalog.IsKnownDefaultViewerPermissionSet(previousDefaults.Skip(1)));
    }

    private static async Task<AuthorizationHandlerContext> AuthorizeAsync(
        string role,
        string? permission,
        string requestedPermission)
    {
        var claims = new List<Claim> { new(ClaimTypes.Role, role) };
        if (permission is not null)
        {
            claims.Add(new Claim(PermissionCatalog.ClaimType, permission));
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
        var requirement = new PermissionRequirement(requestedPermission);
        var context = new AuthorizationHandlerContext([requirement], principal, null);
        await new PermissionHandler().HandleAsync(context);
        return context;
    }
}
