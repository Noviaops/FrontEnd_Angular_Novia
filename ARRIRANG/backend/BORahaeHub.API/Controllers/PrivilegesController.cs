using BORahaeHub.API.Authorization;
using BORahaeHub.API.Data;
using BORahaeHub.API.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BORahaeHub.API.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public sealed class PrivilegesController(
    ApplicationDbContext db,
    RoleManager<IdentityRole> roleManager) : ControllerBase
{
    [HttpGet("roles")]
    [Authorize(Policy = PermissionCatalog.Prefix + "privileges.view")]
    public async Task<ActionResult<IReadOnlyList<RolePermissionsDto>>> GetRoles(CancellationToken cancellationToken)
    {
        var roles = await roleManager.Roles.OrderBy(role => role.Name).ToListAsync(cancellationToken);
        var links = await db.RolePermissions.AsNoTracking().ToListAsync(cancellationToken);
        return Ok(roles.Select(role => new RolePermissionsDto(
            role.Id, role.Name ?? string.Empty,
            role.Name == "Admin"
                ? PermissionCatalog.All.Keys.Order().ToArray()
                : links.Where(link => link.RoleId == role.Id).Select(link => link.PermissionKey).Order().ToArray())).ToArray());
    }

    [HttpGet("permissions")]
    [Authorize(Policy = PermissionCatalog.Prefix + "privileges.view")]
    public async Task<ActionResult<IReadOnlyList<PermissionDto>>> GetPermissions(CancellationToken cancellationToken)
    {
        var permissions = await db.Permissions.AsNoTracking().OrderBy(item => item.Key).ToListAsync(cancellationToken);
        return Ok(permissions.Select(item => new PermissionDto(item.Key, item.Description)).ToArray());
    }

    [HttpGet("roles/{id}/permissions")]
    [Authorize(Policy = PermissionCatalog.Prefix + "privileges.view")]
    public async Task<ActionResult<IReadOnlyList<string>>> GetRolePermissions(string id, CancellationToken cancellationToken)
    {
        var role = await roleManager.FindByIdAsync(id);
        if (role is null) return NotFound();
        if (role.Name == "Admin") return Ok(PermissionCatalog.All.Keys.Order().ToArray());
        var keys = await db.RolePermissions.AsNoTracking().Where(item => item.RoleId == id)
            .Select(item => item.PermissionKey).ToListAsync(cancellationToken);
        return Ok(keys);
    }

    [HttpPut("roles/{id}/permissions")]
    [Authorize(Policy = PermissionCatalog.Prefix + "privileges.manage")]
    public async Task<IActionResult> UpdateRolePermissions(
        string id,
        UpdateRolePermissionsRequest request,
        CancellationToken cancellationToken)
    {
        var role = await roleManager.FindByIdAsync(id);
        if (role is null) return NotFound();
        var requested = request.PermissionKeys.Distinct(StringComparer.Ordinal).ToArray();
        if (role.Name == "Admin")
        {
            var allPermissions = PermissionCatalog.All.Keys.ToHashSet(StringComparer.Ordinal);
            return allPermissions.SetEquals(requested)
                ? NoContent()
                : BadRequest(new { message = "Admin is a Super Admin and always has every permission." });
        }
        var valid = await db.Permissions.Where(item => requested.Contains(item.Key))
            .Select(item => item.Key).ToListAsync(cancellationToken);
        if (valid.Count != requested.Length) return BadRequest(new { message = "One or more permission keys are not recognized." });

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var userIds = await db.UserRoles.Where(userRole => userRole.RoleId == id)
            .Select(userRole => userRole.UserId).Distinct().ToArrayAsync(cancellationToken);
        var existing = await db.RolePermissions.Where(item => item.RoleId == id).ToListAsync(cancellationToken);
        db.RolePermissions.RemoveRange(existing);
        db.RolePermissions.AddRange(requested.Select(key => new BORahaeHub.API.Models.RolePermission { RoleId = id, PermissionKey = key }));
        await db.SaveChangesAsync(cancellationToken);
        if (userIds.Length > 0)
        {
            await db.RefreshTokens
                .Where(token => userIds.Contains(token.UserId) && token.RevokedAt == null)
                .ExecuteUpdateAsync(setters => setters.SetProperty(token => token.RevokedAt, DateTime.UtcNow), cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }
}
