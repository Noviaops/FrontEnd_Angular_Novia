using System.Security.Claims;
using BORahaeHub.API.Data;
using BORahaeHub.API.DTOs;
using BORahaeHub.API.Models;
using BORahaeHub.API.Services;
using BORahaeHub.API.Authorization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BORahaeHub.API.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext db,
    JwtTokenService tokenService,
    IConfiguration configuration) : ControllerBase
{
    private const string RefreshCookieName = "borahae_refresh";

    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            FullName = request.FullName,
            EmailConfirmed = true,
            LockoutEnabled = true,
        };
        var result = await userManager.CreateAsync(user, request.Password);
        if (!result.Succeeded) return BadRequest(new { errors = result.Errors.Select(error => error.Description) });

        var roleResult = await userManager.AddToRoleAsync(user, "Viewer");
        if (!roleResult.Succeeded)
        {
            await userManager.DeleteAsync(user);
            return Problem("The default Viewer role is not available.", statusCode: StatusCodes.Status500InternalServerError);
        }
        return Created("/api/auth/me", new { user.Id, user.Email, user.FullName });
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null || !user.IsActive) return Unauthorized(new { message = "Email or password is incorrect." });
        if (await userManager.IsLockedOutAsync(user)) return Unauthorized(new { message = "Account is temporarily locked." });
        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            await userManager.AccessFailedAsync(user);
            return Unauthorized(new { message = "Email or password is incorrect." });
        }

        await userManager.ResetAccessFailedCountAsync(user);
        return Ok(await IssueTokensAsync(user));
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> Refresh(CancellationToken cancellationToken)
    {
        if (!Request.Cookies.TryGetValue(RefreshCookieName, out var rawToken) || string.IsNullOrWhiteSpace(rawToken))
        {
            return NoContent();
        }

        var tokenHash = JwtTokenService.HashRefreshToken(rawToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var stored = await db.RefreshTokens.Include(token => token.User)
            .SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);
        if (stored is null || stored.RevokedAt is not null || stored.ExpiresAt <= DateTime.UtcNow || !stored.User.IsActive)
        {
            ClearRefreshCookie();
            return Unauthorized(new { message = "Refresh session is invalid or expired. Please sign in again." });
        }

        var revoked = await db.RefreshTokens
            .Where(token => token.Id == stored.Id
                && token.RevokedAt == null
                && token.ExpiresAt > DateTime.UtcNow
                && token.User.IsActive)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(token => token.RevokedAt, DateTime.UtcNow),
                cancellationToken);
        if (revoked != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            ClearRefreshCookie();
            return Unauthorized(new { message = "Refresh session is invalid or expired. Please sign in again." });
        }

        var response = await IssueTokensAsync(stored.User, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(response);
    }

    [AllowAnonymous]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (Request.Cookies.TryGetValue(RefreshCookieName, out var rawToken) && !string.IsNullOrWhiteSpace(rawToken))
        {
            var tokenHash = JwtTokenService.HashRefreshToken(rawToken);
            var stored = await db.RefreshTokens.SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);
            if (stored is not null && stored.RevokedAt is null) stored.RevokedAt = DateTime.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
        }
        ClearRefreshCookie();
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<AuthUserDto>> Me()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var user = userId is null ? null : await userManager.FindByIdAsync(userId);
        if (user is null || !user.IsActive) return Unauthorized();
        return Ok(await CreateUserDtoAsync(user));
    }

    private async Task<AuthResponse> IssueTokensAsync(ApplicationUser user, CancellationToken cancellationToken = default)
    {
        var rawRefreshToken = JwtTokenService.CreateRefreshToken();
        var refreshToken = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = JwtTokenService.HashRefreshToken(rawRefreshToken),
            ExpiresAt = DateTime.UtcNow.AddDays(configuration.GetValue("Jwt:RefreshTokenDays", 14)),
        };
        db.RefreshTokens.Add(refreshToken);
        await db.SaveChangesAsync(cancellationToken);
        var (accessToken, expiresAt) = await tokenService.CreateAccessTokenAsync(user, refreshToken.Id, cancellationToken);
        SetRefreshCookie(rawRefreshToken);
        return new AuthResponse(accessToken, expiresAt, await CreateUserDtoAsync(user));
    }

    private async Task<AuthUserDto> CreateUserDtoAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        var roleIds = await db.Roles.Where(role => roles.Contains(role.Name!)).Select(role => role.Id).ToListAsync();
        var permissions = roles.Contains("Admin", StringComparer.Ordinal)
            ? PermissionCatalog.All.Keys.Order().ToArray()
            : await db.RolePermissions
                .Where(item => roleIds.Contains(item.RoleId))
                .Select(item => item.PermissionKey).Distinct().ToArrayAsync();
        return new AuthUserDto(user.Id, user.Email ?? string.Empty, user.FullName, roles.ToArray(), permissions);
    }

    private void SetRefreshCookie(string token)
    {
        Response.Cookies.Append(RefreshCookieName, token, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = "/api/auth",
            MaxAge = TimeSpan.FromDays(configuration.GetValue("Jwt:RefreshTokenDays", 14)),
        });
    }

    private void ClearRefreshCookie() => Response.Cookies.Delete(RefreshCookieName, new CookieOptions
    {
        HttpOnly = true,
        Secure = Request.IsHttps,
        SameSite = SameSiteMode.Lax,
        Path = "/api/auth",
    });
}
