using BORahaeHub.API.Authorization;
using BORahaeHub.API.Data;
using BORahaeHub.API.DTOs;
using BORahaeHub.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BORahaeHub.API.Controllers;

[ApiController]
[Route("api/users")]
[Authorize]
public sealed class UsersController(
    UserManager<ApplicationUser> users,
    RoleManager<IdentityRole> roles,
    ApplicationDbContext db) : ApiControllerBase
{
    [HttpGet]
    [Authorize(Policy = PermissionCatalog.Prefix + "users.view")]
    public async Task<ActionResult<IReadOnlyList<UserSummaryDto>>> GetAll()
    {
        var result = new List<UserSummaryDto>();
        foreach (var user in users.Users.OrderBy(user => user.FullName))
        {
            var userRoles = await users.GetRolesAsync(user);
            result.Add(ToDto(user, userRoles.FirstOrDefault() ?? "Viewer"));
        }
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = PermissionCatalog.Prefix + "users.create")]
    public async Task<ActionResult<UserSummaryDto>> Create(CreateUserRequest request)
    {
        if (!await roles.RoleExistsAsync(request.Role)) return BadRequest(new { message = "The selected role does not exist." });
        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FullName = request.FullName.Trim(),
            IsActive = request.IsActive,
            EmailConfirmed = true,
            LockoutEnabled = true,
        };
        var createResult = await users.CreateAsync(user, request.Password);
        if (!createResult.Succeeded) return BadRequest(new { errors = createResult.Errors.Select(error => error.Description) });
        var roleResult = await users.AddToRoleAsync(user, request.Role);
        if (!roleResult.Succeeded)
        {
            await users.DeleteAsync(user);
            return BadRequest(new { errors = roleResult.Errors.Select(error => error.Description) });
        }
        return CreatedAtAction(nameof(GetAll), value: ToDto(user, request.Role));
    }

    [HttpPut("{id}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "users.update")]
    public async Task<ActionResult<UserSummaryDto>> Update(string id, UpdateUserRequest request)
    {
        var user = await users.FindByIdAsync(id);
        if (user is null) return NotFound();
        if (!await roles.RoleExistsAsync(request.Role)) return BadRequest(new { message = "The selected role does not exist." });

        if (id == CurrentUserId && !request.IsActive)
        {
            return Conflict(new { message = "You cannot deactivate your own account." });
        }

        var previousRoles = await users.GetRolesAsync(user);
        var roleChanged = previousRoles.Count != 1 || !previousRoles.Contains(request.Role, StringComparer.Ordinal);
        var wasActive = user.IsActive;
        user.FullName = request.FullName.Trim();
        user.IsActive = request.IsActive;
        user.UpdatedAt = DateTime.UtcNow;
        var emailResult = await users.SetEmailAsync(user, request.Email);
        if (!emailResult.Succeeded) return BadRequest(new { errors = emailResult.Errors.Select(error => error.Description) });
        var nameResult = await users.SetUserNameAsync(user, request.Email);
        if (!nameResult.Succeeded) return BadRequest(new { errors = nameResult.Errors.Select(error => error.Description) });
        var updateResult = await users.UpdateAsync(user);
        if (!updateResult.Succeeded) return BadRequest(new { errors = updateResult.Errors.Select(error => error.Description) });

        if (roleChanged || (wasActive && !user.IsActive))
        {
            await RevokeSessionsAsync(user.Id);
        }
        if (roleChanged)
        {
            var removeResult = await users.RemoveFromRolesAsync(user, previousRoles);
            if (!removeResult.Succeeded) return BadRequest(new { errors = removeResult.Errors.Select(error => error.Description) });
            var addResult = await users.AddToRoleAsync(user, request.Role);
            if (!addResult.Succeeded) return BadRequest(new { errors = addResult.Errors.Select(error => error.Description) });
        }
        return Ok(ToDto(user, request.Role));
    }

    [HttpDelete("{id}")]
    [Authorize(Policy = PermissionCatalog.Prefix + "users.delete")]
    public async Task<IActionResult> Delete(string id)
    {
        if (id == CurrentUserId) return Conflict(new { message = "You cannot deactivate your own account." });
        var user = await users.FindByIdAsync(id);
        if (user is null || !user.IsActive) return NotFound();
        user.IsActive = false;
        user.UpdatedAt = DateTime.UtcNow;
        var result = await users.UpdateAsync(user);
        if (!result.Succeeded) return BadRequest(new { errors = result.Errors.Select(error => error.Description) });
        await RevokeSessionsAsync(user.Id);
        return NoContent();
    }

    private Task<int> RevokeSessionsAsync(string userId) =>
        db.RefreshTokens
            .Where(token => token.UserId == userId && token.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(token => token.RevokedAt, DateTime.UtcNow));

    private static UserSummaryDto ToDto(ApplicationUser user, string role) =>
        new(user.Id, user.FullName, user.Email ?? string.Empty, role, user.IsActive ? "Active" : "Inactive");
}
