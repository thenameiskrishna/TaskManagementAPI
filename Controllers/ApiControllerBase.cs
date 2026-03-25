using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using TaskManagementAPI.Common;

namespace TaskManagementAPI.Controllers;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected Guid CurrentUserId
    {
        get
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrWhiteSpace(claim) || !Guid.TryParse(claim, out var id))
                throw new UnauthorizedException("Invalid or missing user identity claim.");
            return id;
        }
    }

    protected string CurrentUserRole =>
        User.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;

    protected bool IsAdmin => CurrentUserRole.Equals("Admin", StringComparison.OrdinalIgnoreCase);
}
