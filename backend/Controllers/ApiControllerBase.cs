using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingApi;

[Authorize(Roles = "Teacher")]
[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    protected Role UserRole => Enum.Parse<Role>(User.FindFirstValue(ClaimTypes.Role)!);
}
