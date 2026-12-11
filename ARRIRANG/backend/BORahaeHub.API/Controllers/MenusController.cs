using BORahaeHub.API.Authorization;
using BORahaeHub.API.Data;
using BORahaeHub.API.DTOs;
using BORahaeHub.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BORahaeHub.API.Controllers;

[ApiController]
[Route("api/menus")]
[Authorize]
public sealed class MenusController(ApplicationDbContext db) : ApiControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool flat = false, CancellationToken cancellationToken = default)
    {
        if (flat && !IsAdmin && !User.HasClaim(PermissionCatalog.ClaimType, "menus.view"))
        {
            return Forbid();
        }
        var all = await db.Menus.AsNoTracking().Where(menu => menu.IsActive)
            .OrderBy(menu => menu.SortOrder).ThenBy(menu => menu.Id).ToListAsync(cancellationToken);
        var permissions = User.Claims.Where(claim => claim.Type == PermissionCatalog.ClaimType)
            .Select(claim => claim.Value).ToHashSet(StringComparer.Ordinal);
        var byParent = all.Where(menu => menu.ParentId.HasValue)
            .GroupBy(menu => menu.ParentId!.Value)
            .ToDictionary(group => group.Key, group => group.OrderBy(menu => menu.SortOrder).ThenBy(menu => menu.Id).ToArray());

        bool IsVisible(MenuItem menu)
        {
            var ownPermission = IsAdmin || menu.PermissionKey is null || permissions.Contains(menu.PermissionKey);
            var hasChildren = byParent.TryGetValue(menu.Id, out var children);
            var hasVisibleChildren = hasChildren && children is not null && children.Any(IsVisible);
            return hasChildren ? (menu.PermissionKey is not null && ownPermission) || hasVisibleChildren : ownPermission;
        }

        var visibleRoots = all.Where(menu => menu.ParentId is null)
            .OrderBy(menu => menu.SortOrder).ThenBy(menu => menu.Id)
            .Where(IsVisible)
            .ToArray();
        if (flat)
        {
            return Ok(Flatten(visibleRoots, byParent).ToArray());
        }
        return Ok(visibleRoots.Select(menu => ToTree(menu, byParent, permissions, IsAdmin)).ToArray());
    }

    [HttpGet("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "menus.view")]
    public async Task<ActionResult<FlatMenuDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var menu = await db.Menus.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id && item.IsActive, cancellationToken);
        return menu is null ? NotFound() : Ok(ToFlat(menu));
    }

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.Prefix + "menus.manage")]
    public async Task<ActionResult<FlatMenuDto>> Create(SaveMenuRequest request, CancellationToken cancellationToken)
    {
        if (!await ValidParentAsync(request.ParentId, null, cancellationToken)) return BadRequest(new { message = "Parent menu does not exist." });
        var menu = new MenuItem();
        Apply(menu, request);
        menu.CreatedAt = DateTime.UtcNow;
        db.Menus.Add(menu);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = menu.Id }, ToFlat(menu));
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "menus.manage")]
    public async Task<ActionResult<FlatMenuDto>> Update(int id, SaveMenuRequest request, CancellationToken cancellationToken)
    {
        var menu = await db.Menus.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (menu is null) return NotFound();
        if (!await ValidParentAsync(request.ParentId, id, cancellationToken)) return BadRequest(new { message = "Parent menu does not exist or would create a cycle." });
        Apply(menu, request);
        menu.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return Ok(ToFlat(menu));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "menus.manage")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var all = await db.Menus.ToListAsync(cancellationToken);
        var root = all.SingleOrDefault(item => item.Id == id);
        if (root is null || !root.IsActive) return NotFound();

        var descendants = new HashSet<int> { id };
        var changed = true;
        while (changed)
        {
            changed = false;
            foreach (var item in all)
            {
                if (item.ParentId.HasValue && descendants.Contains(item.ParentId.Value) && descendants.Add(item.Id))
                {
                    changed = true;
                }
            }
        }
        foreach (var item in all.Where(item => descendants.Contains(item.Id)))
        {
            item.IsActive = false;
            item.UpdatedAt = DateTime.UtcNow;
        }
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private async Task<bool> ValidParentAsync(int? parentId, int? currentId, CancellationToken cancellationToken)
    {
        if (parentId is null) return true;
        if (parentId == currentId) return false;
        var all = await db.Menus.AsNoTracking().ToListAsync(cancellationToken);
        var parent = all.SingleOrDefault(menu => menu.Id == parentId && menu.IsActive);
        if (parent is null) return false;
        var visited = new HashSet<int>();
        while (parent is not null)
        {
            if (!visited.Add(parent.Id) || parent.Id == currentId) return false;
            parent = parent.ParentId is null ? null : all.SingleOrDefault(menu => menu.Id == parent.ParentId && menu.IsActive);
        }
        return true;
    }

    private static void Apply(MenuItem menu, SaveMenuRequest request)
    {
        menu.Name = request.Label.Trim();
        menu.Route = request.Route.Trim();
        menu.Icon = request.Icon.Trim();
        menu.ParentId = request.ParentId;
        menu.SortOrder = request.SortOrder;
        menu.IsActive = request.IsActive;
        menu.PermissionKey = request.PermissionKey?.Trim();
    }

    private static IEnumerable<FlatMenuDto> Flatten(
        IEnumerable<MenuItem> items,
        IReadOnlyDictionary<int, MenuItem[]> byParent)
    {
        foreach (var item in items)
        {
            yield return ToFlat(item);
            if (byParent.TryGetValue(item.Id, out var children))
            {
                foreach (var child in Flatten(children, byParent)) yield return child;
            }
        }
    }

    private static MenuDto ToTree(
        MenuItem menu,
        IReadOnlyDictionary<int, MenuItem[]> byParent,
        IReadOnlySet<string> permissions,
        bool isAdmin)
    {
        var children = byParent.GetValueOrDefault(menu.Id, [])
            .Where(child => CanSee(child, byParent, permissions, isAdmin))
            .Select(child => ToTree(child, byParent, permissions, isAdmin))
            .ToArray();
        return new MenuDto(menu.Id, menu.Name, menu.Route, menu.Icon, menu.ParentId, menu.SortOrder, menu.PermissionKey, children);
    }

    private static bool CanSee(
        MenuItem menu,
        IReadOnlyDictionary<int, MenuItem[]> byParent,
        IReadOnlySet<string> permissions,
        bool isAdmin)
    {
        var ownPermission = isAdmin || menu.PermissionKey is null || permissions.Contains(menu.PermissionKey);
        var children = byParent.GetValueOrDefault(menu.Id, []);
        return children.Length > 0
            ? (menu.PermissionKey is not null && ownPermission) || children.Any(child => CanSee(child, byParent, permissions, isAdmin))
            : ownPermission;
    }

    private static FlatMenuDto ToFlat(MenuItem menu) =>
        new(menu.Id, menu.Name, menu.Route, menu.Icon, menu.ParentId, menu.SortOrder, menu.PermissionKey);
}
