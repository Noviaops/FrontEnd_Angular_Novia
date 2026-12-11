using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;

namespace BORahaeHub.API.Controllers;

public abstract class ApiControllerBase : ControllerBase
{
    protected string CurrentUserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The authenticated user id is missing.");

    protected bool IsAdmin => User.IsInRole("Admin");
}
