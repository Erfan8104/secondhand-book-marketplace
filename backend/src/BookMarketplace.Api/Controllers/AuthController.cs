using BookMarketplace.Api.Auth;
using BookMarketplace.Application.Auth.DTOs;
using BookMarketplace.Application.Auth.Interfaces;
using BookMarketplace.Application.Common.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookMarketplace.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    IAuthService authService,
    IWebHostEnvironment environment) : ControllerBase
{
    private bool UseSecureCookies => !environment.IsDevelopment();

    private string? ClientIp =>
        HttpContext.Connection.RemoteIpAddress?.ToString();

    [HttpPost("register")]
    public async Task<ActionResult<UserResponse>> Register(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.RegisterAsync(
            request,
            ClientIp,
            cancellationToken);

        AuthCookies.Append(Response, result.Tokens, UseSecureCookies);

        return CreatedAtAction(nameof(Me), null, result.User);
    }

    [HttpPost("login")]
    public async Task<ActionResult<UserResponse>> Login(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await authService.LoginAsync(
            request,
            ClientIp,
            cancellationToken);

        AuthCookies.Append(Response, result.Tokens, UseSecureCookies);

        return Ok(result.User);
    }

    [HttpPost("refresh")]
    public async Task<ActionResult<UserResponse>> Refresh(
        CancellationToken cancellationToken)
    {
        var refreshToken =
            Request.Cookies[AuthCookies.RefreshToken] ?? string.Empty;

        try
        {
            var result = await authService.RefreshAsync(
                refreshToken,
                ClientIp,
                cancellationToken);

            AuthCookies.Append(Response, result.Tokens, UseSecureCookies);

            return Ok(result.User);
        }
        catch (AuthenticationFailedException exception)
        {
            // Remove the dead cookies so the browser stops retrying.
            // We return the response directly instead of rethrowing:
            // the exception middleware clears response headers, which
            // would also remove these Set-Cookie headers.
            AuthCookies.Clear(Response, UseSecureCookies);

            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Unauthorized",
                detail: exception.Message);
        }
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
        CancellationToken cancellationToken)
    {
        var refreshToken = Request.Cookies[AuthCookies.RefreshToken];

        if (!string.IsNullOrEmpty(refreshToken))
        {
            await authService.LogoutAsync(refreshToken, cancellationToken);
        }

        AuthCookies.Clear(Response, UseSecureCookies);

        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserResponse>> Me(
        CancellationToken cancellationToken)
    {
        var subject = User.FindFirst("sub")?.Value;

        if (!Guid.TryParse(subject, out var userId))
        {
            return Unauthorized();
        }

        return Ok(await authService.GetCurrentUserAsync(
            userId,
            cancellationToken));
    }
}