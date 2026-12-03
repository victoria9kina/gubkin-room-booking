using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace BookingApi;

[Route("api/auth")]
public class AuthController(BookingDb db, SigningCredentials signing, TimeProvider clock) : ApiControllerBase
{
    [AllowAnonymous, HttpPost("login")]
    public async Task<LoginResponse> Login(LoginRequest request)
    {
        var user = await db.Users.SingleOrDefaultAsync(u => u.Login == request.Login.Trim());
        var hasher = new PasswordHasher<User>();
        if (user is null || user.Role != Role.Teacher || hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) ==
            PasswordVerificationResult.Failed)
            throw new ApiError(401, "Неверный логин или пароль.");

        var now = clock.GetUtcNow().UtcDateTime;
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Role, user.Role.ToString())
        };
        var token = new JwtSecurityToken("booking-api", "booking-client", claims, now, now.AddHours(8), signing);
        return new LoginResponse(new JwtSecurityTokenHandler().WriteToken(token), Profile(user));
    }

    [HttpGet("me")]
    public async Task<UserProfile> Me() =>
        Profile(await db.Users.FindAsync(UserId) ?? throw new ApiError(404, "Пользователь не найден."));

    private static UserProfile Profile(User user) => new(user.Id, user.Login, user.Name, user.Role);
}
