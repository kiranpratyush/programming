using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Experiment.DotNet.Auth.Controllers;

public class NewUser
{
    public required string UserId { get; set; }

    public required string Password { get; set; }
}

[Route("api/[controller]")]
[ApiController]
public class AuthController : ControllerBase
{
    [HttpPost("login")]
    public async Task<IActionResult> LoginAsync([FromBody] NewUser user)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, user.UserId),
            new Claim(ClaimTypes.Role, "Administrator")
        };
        var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var authProperties = new AuthenticationProperties { };
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity), authProperties);
        return Ok();
    }

    [HttpGet("route")]
    [Authorize]
    public Task<IActionResult> RestrictedRoute()
    {
        return Task.FromResult<IActionResult>(Ok("Hello world"));
    }
}
