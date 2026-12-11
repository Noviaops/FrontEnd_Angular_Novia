using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace BORahaeHub.API.Authorization;

public sealed record PermissionRequirement(string PermissionKey) : IAuthorizationRequirement;

public sealed class PermissionHandler : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (context.User.IsInRole("Admin")
            || context.User.Claims.Any(claim => claim.Type == PermissionCatalog.ClaimType && claim.Value == requirement.PermissionKey))
        {
            context.Succeed(requirement);
        }
        return Task.CompletedTask;
    }
}

public sealed class PermissionPolicyProvider(IOptions<AuthorizationOptions> options) : DefaultAuthorizationPolicyProvider(options)
{
    public override Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (!policyName.StartsWith(PermissionCatalog.Prefix, StringComparison.Ordinal))
        {
            return base.GetPolicyAsync(policyName);
        }

        var permissionKey = policyName[PermissionCatalog.Prefix.Length..];
        var policy = new AuthorizationPolicyBuilder()
            .AddRequirements(new PermissionRequirement(permissionKey))
            .Build();
        return Task.FromResult<AuthorizationPolicy?>(policy);
    }
}
