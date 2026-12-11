using BORahaeHub.API.Authorization;
using BORahaeHub.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BORahaeHub.API.Data;

public static class DbSeeder
{
    public static async Task InitializeAsync(
        ApplicationDbContext db,
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        await db.Database.MigrateAsync(cancellationToken);

        foreach (var roleName in new[] { "Admin", "Editor", "Viewer" })
        {
            if (await roleManager.RoleExistsAsync(roleName)) continue;
            var result = await roleManager.CreateAsync(new IdentityRole(roleName));
            EnsureSucceeded(result, $"Could not create role {roleName}.");
        }

        foreach (var permission in PermissionCatalog.All)
        {
            if (!await db.Permissions.AnyAsync(item => item.Key == permission.Key, cancellationToken))
            {
                db.Permissions.Add(new Permission { Key = permission.Key, Description = permission.Value });
            }
        }
        await db.SaveChangesAsync(cancellationToken);

        foreach (var roleName in new[] { "Admin", "Editor", "Viewer" })
        {
            var role = await roleManager.FindByNameAsync(roleName)
                ?? throw new InvalidOperationException($"Role {roleName} was not created.");
            IEnumerable<string> allowed = roleName switch
            {
                "Admin" => PermissionCatalog.All.Keys,
                "Editor" => PermissionCatalog.Editor,
                _ => PermissionCatalog.Viewer,
            };
            var roleHasConfiguredPermissions = await db.RolePermissions.AnyAsync(
                item => item.RoleId == role.Id,
                cancellationToken);
            if (roleHasConfiguredPermissions) continue;

            foreach (var key in allowed)
            {
                db.RolePermissions.Add(new RolePermission { RoleId = role.Id, PermissionKey = key });
            }
        }

        await MigrateDefaultViewerPermissionsAsync(db, roleManager, cancellationToken);

        var seedMenus = !await db.Menus.AnyAsync(cancellationToken);
        if (seedMenus)
        {
            db.Menus.AddRange(
                new MenuItem { Id = 1, Name = "Dashboard", Route = "/dashboard", Icon = "bi-grid-1x2", SortOrder = 1, PermissionKey = "dashboard.view" },
                new MenuItem { Id = 2, Name = "Todos", Route = "/todos", Icon = "bi-check2-square", SortOrder = 2, PermissionKey = "todos.view" },
                new MenuItem { Id = 3, Name = "Products", Route = "/products", Icon = "bi-box-seam", SortOrder = 3, PermissionKey = "products.view" },
                new MenuItem { Id = 4, Name = "Sales", Route = "/sales", Icon = "bi-cart3", SortOrder = 4, PermissionKey = "sales.view" },
                new MenuItem { Id = 41, Name = "Sales History", Route = "/sales/history", Icon = "bi-clock-history", ParentId = 4, SortOrder = 1, PermissionKey = "sales.view" },
                new MenuItem { Id = 5, Name = "Admin", Route = "/admin/users", Icon = "bi-gear", SortOrder = 5 },
                new MenuItem { Id = 51, Name = "Users", Route = "/admin/users", Icon = "bi-people", ParentId = 5, SortOrder = 1, PermissionKey = "users.view" },
                new MenuItem { Id = 52, Name = "Menus", Route = "/admin/menus", Icon = "bi-list-nested", ParentId = 5, SortOrder = 2, PermissionKey = "menus.view" },
                new MenuItem { Id = 53, Name = "Privileges", Route = "/admin/privileges", Icon = "bi-shield-lock", ParentId = 5, SortOrder = 3, PermissionKey = "privileges.view" },
                new MenuItem { Id = 6, Name = "BTS Members", Route = "/members", Icon = "bi-people-fill", SortOrder = 6, PermissionKey = "members.view" },
                new MenuItem { Id = 7, Name = "ARIRANG Album", Route = "/album", Icon = "bi-music-note-list", SortOrder = 7, PermissionKey = "albums.view" },
                new MenuItem { Id = 8, Name = "ARMY Stay Sharing", Route = "/stay-sharing", Icon = "bi-house-heart", SortOrder = 8, PermissionKey = "stay-sharing.view" },
                new MenuItem { Id = 9, Name = "Custom Menu", Route = "/custom/9001", Icon = "bi-stars", SortOrder = 9, PermissionKey = "dashboard.view" });
        }

        if (seedMenus)
        {
            await db.Database.OpenConnectionAsync(cancellationToken);
            var identityInsertEnabled = false;
            try
            {
                await db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT [dbo].[Menus] ON", cancellationToken);
                identityInsertEnabled = true;
                await db.SaveChangesAsync(cancellationToken);
            }
            finally
            {
                if (identityInsertEnabled)
                {
                    await db.Database.ExecuteSqlRawAsync("SET IDENTITY_INSERT [dbo].[Menus] OFF", cancellationToken);
                }
                await db.Database.CloseConnectionAsync();
            }
        }
        else
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        await SeedProductsAsync(db, cancellationToken);
        await SeedAdminAsync(userManager, configuration);
    }

    private static async Task MigrateDefaultViewerPermissionsAsync(
        ApplicationDbContext db,
        RoleManager<IdentityRole> roleManager,
        CancellationToken cancellationToken)
    {
        var viewerRole = await roleManager.FindByNameAsync("Viewer")
            ?? throw new InvalidOperationException("The Viewer role was not created.");
        var existing = await db.RolePermissions
            .Where(item => item.RoleId == viewerRole.Id)
            .ToListAsync(cancellationToken);
        if (!PermissionCatalog.IsKnownDefaultViewerPermissionSet(existing.Select(item => item.PermissionKey)))
        {
            return;
        }

        var userIds = await db.UserRoles
            .Where(item => item.RoleId == viewerRole.Id)
            .Select(item => item.UserId)
            .Distinct()
            .ToArrayAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var existingKeys = existing.Select(item => item.PermissionKey).ToHashSet(StringComparer.Ordinal);
        db.RolePermissions.RemoveRange(existing.Where(item => !PermissionCatalog.Viewer.Contains(item.PermissionKey)));
        db.RolePermissions.AddRange(PermissionCatalog.Viewer
            .Where(key => !existingKeys.Contains(key))
            .Select(key => new RolePermission { RoleId = viewerRole.Id, PermissionKey = key }));
        await db.SaveChangesAsync(cancellationToken);
        if (userIds.Length > 0)
        {
            await db.RefreshTokens
                .Where(token => userIds.Contains(token.UserId) && token.RevokedAt == null)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(token => token.RevokedAt, DateTime.UtcNow),
                    cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }

    private static async Task SeedProductsAsync(ApplicationDbContext db, CancellationToken cancellationToken)
    {
        var seedProducts = new[]
        {
            new Product { Name = "ARMY Bomb Ver 4 SE", Description = "Official BTS ARMY Bomb special edition lightstick.", Category = "Lightstick", Brand = "BIGHIT MUSIC", Price = 1200000m, Stock = 125, ImageUrl = "https://shopee.co.id/LIGHTSTICK-BTS-OFFICIAL-VER-4-SE-SPECIAL-EDITION-ARMY-BOMB-VERSI-4-i.545323754.17690472872" },
            new Product { Name = "Map Of The Soul 7", Description = "BTS album Map of the Soul: 7.", Category = "Album", Brand = "BIGHIT MUSIC", Price = 700000m, Stock = 24, ImageUrl = "https://shopee.co.id/BTS-MAP-OF-THE-SOUL-7-ALBUM-BTS-MOTS-7-i.50727502.9052829511" },
            new Product { Name = "ARIRANG Album Weverse Ver.", Description = "ARIRANG album collectible edition.", Category = "Album", Brand = "HYBE", Price = 850000m, Stock = 18 },
            new Product { Name = "Jungkook Golden Photocard", Description = "Official-style BTS Golden concept photocard.", Category = "Photocard", Brand = "BIGHIT MUSIC", Price = 125000m, Stock = 50 },
            new Product { Name = "Permission to Dance Hoodie", Description = "Purple community-inspired Permission to Dance hoodie.", Category = "Clothing", Brand = "BTS Official", Price = 675000m, Stock = 12 },
        };

        foreach (var seedProduct in seedProducts)
        {
            if (!await db.Products.AnyAsync(
                product => product.Name == seedProduct.Name,
                cancellationToken))
            {
                db.Products.Add(seedProduct);
            }
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedAdminAsync(UserManager<ApplicationUser> userManager, IConfiguration configuration)
    {
        var email = configuration["SeedAdmin:Email"];
        var password = configuration["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(email) && string.IsNullOrWhiteSpace(password)) return;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Set both SeedAdmin:Email and SeedAdmin:Password, or leave both unset.");
        }

        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (!existing.IsActive || !await userManager.IsInRoleAsync(existing, "Admin"))
            {
                throw new InvalidOperationException(
                    "The configured seed administrator already exists but is not an active Admin. No existing account was changed.");
            }
            return;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = "BORahae Hub Admin",
            EmailConfirmed = true,
            LockoutEnabled = true,
        };
        var createResult = await userManager.CreateAsync(user, password);
        EnsureSucceeded(createResult, "Could not create the configured seed administrator.");
        var roleResult = await userManager.AddToRoleAsync(user, "Admin");
        EnsureSucceeded(roleResult, "Could not assign the Admin role to the seed administrator.");
    }

    private static void EnsureSucceeded(IdentityResult result, string message)
    {
        if (!result.Succeeded)
        {
            throw new InvalidOperationException($"{message} {string.Join("; ", result.Errors.Select(error => error.Description))}");
        }
    }
}
