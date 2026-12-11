using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BORahaeHub.API.Authorization;
using BORahaeHub.API.Data;
using BORahaeHub.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace BORahaeHub.API.Services;

public sealed class JwtTokenService(
    IConfiguration configuration,
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext db)
{
    public const string SessionIdClaimType = "session_id";

    public async Task<(string Token, DateTime ExpiresAt)> CreateAccessTokenAsync(
        ApplicationUser user,
        int refreshTokenId,
        CancellationToken cancellationToken = default)
    {
        var key = configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("JWT signing key is not configured.");
        var expiresAt = DateTime.UtcNow.AddMinutes(configuration.GetValue("Jwt:AccessTokenMinutes", 10));
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(ClaimTypes.NameIdentifier, user.Id),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(ClaimTypes.Name, user.FullName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new(SessionIdClaimType, refreshTokenId.ToString(System.Globalization.CultureInfo.InvariantCulture)),
        };

        var roleNames = await userManager.GetRolesAsync(user);
        claims.AddRange(roleNames.Select(role => new Claim(ClaimTypes.Role, role)));

        var roleIds = await db.Roles
            .Where(role => roleNames.Contains(role.Name!))
            .Select(role => role.Id)
            .ToListAsync(cancellationToken);
        var keys = roleNames.Contains("Admin", StringComparer.Ordinal)
            ? PermissionCatalog.All.Keys.ToList()
            : await db.RolePermissions
                .Where(item => roleIds.Contains(item.RoleId))
                .Select(item => item.PermissionKey)
                .Distinct()
                .ToListAsync(cancellationToken);
        claims.AddRange(keys.Select(permission => new Claim(PermissionCatalog.ClaimType, permission)));

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);
        var jwt = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"],
            audience: configuration["Jwt:Audience"],
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt,
            signingCredentials: credentials);
        return (new JwtSecurityTokenHandler().WriteToken(jwt), expiresAt);
    }

    public static string CreateRefreshToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    public static string HashRefreshToken(string token) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
