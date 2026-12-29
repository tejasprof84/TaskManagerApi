using Microsoft.AspNetCore.Mvc;
using TaskManagerApi.Dtos;
using TaskManagerApi.Services;

namespace TaskManagerApi.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService auth) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request, CancellationToken ct)
    {
        AuthResponse? response = await auth.RegisterAsync(request, ct);
        return response is null
            ? Problem("This email is already registered.", statusCode: StatusCodes.Status409Conflict)
            : Ok(response);
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        AuthResponse? response = await auth.LoginAsync(request, ct);
        return response is null
            ? Problem("Email or password is wrong.", statusCode: StatusCodes.Status401Unauthorized)
            : Ok(response);
    }
}
