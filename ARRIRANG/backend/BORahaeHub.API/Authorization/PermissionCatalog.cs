namespace BORahaeHub.API.Authorization;

public static class PermissionCatalog
{
    public const string ClaimType = "permission";
    public const string Prefix = "permission:";

    public static readonly IReadOnlyDictionary<string, string> All = new Dictionary<string, string>
    {
        ["dashboard.view"] = "View dashboard statistics",
        ["products.view"] = "View products",
        ["products.create"] = "Create products",
        ["products.update"] = "Update products",
        ["products.delete"] = "Delete products",
        ["todos.view"] = "View todos",
        ["todos.create"] = "Create todos",
        ["todos.update"] = "Update todos",
        ["todos.delete"] = "Delete todos",
        ["sales.view"] = "View sales",
        ["sales.create"] = "Create sales",
        ["sales.update"] = "Update sales",
        ["sales.delete"] = "Delete sales",
        ["users.view"] = "View users",
        ["users.create"] = "Create users",
        ["users.update"] = "Update users",
        ["users.delete"] = "Deactivate users",
        ["menus.view"] = "View menus",
        ["menus.manage"] = "Manage menus",
        ["privileges.view"] = "View roles and permissions",
        ["privileges.manage"] = "Manage role permissions",
        ["members.view"] = "View BTS member profiles",
        ["members.manage"] = "Manage BTS member profiles",
        ["albums.view"] = "View album information",
        ["albums.manage"] = "Manage albums and tracks",
        ["stay-sharing.view"] = "View stay-sharing listings",
        ["stay-sharing.manage"] = "Manage stay-sharing listings",
    };

    public static readonly IReadOnlySet<string> Viewer = All.Keys
        .Where(key => key == "sales.create"
            || (key.EndsWith(".view", StringComparison.Ordinal)
                && !key.StartsWith("users.", StringComparison.Ordinal)
                && !key.StartsWith("menus.", StringComparison.Ordinal)
                && !key.StartsWith("privileges.", StringComparison.Ordinal)))
        .ToHashSet(StringComparer.Ordinal);

    public static bool IsKnownDefaultViewerPermissionSet(IEnumerable<string> permissionKeys)
    {
        var existing = permissionKeys.ToHashSet(StringComparer.Ordinal);
        var legacy = All.Keys.Where(key => key.EndsWith(".view", StringComparison.Ordinal));
        var previousDefault = Viewer.Where(key => key != "sales.create");
        return existing.SetEquals(legacy) || existing.SetEquals(previousDefault);
    }

    public static readonly IReadOnlySet<string> Editor = All.Keys
        .Where(key => !key.StartsWith("users.", StringComparison.Ordinal)
            && !key.StartsWith("menus.", StringComparison.Ordinal)
            && !key.StartsWith("privileges.", StringComparison.Ordinal))
        .ToHashSet(StringComparer.Ordinal);
}
