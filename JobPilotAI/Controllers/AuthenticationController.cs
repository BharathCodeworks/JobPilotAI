using JobPilotAI.Application.DTOs.Authentication;
using JobPilotAI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using Microsoft.AspNetCore.RateLimiting;

namespace JobPilotAI.Controllers;

[ApiController]
[Route("api/auth")]
[Route("api/v1/auth")]
public sealed class AuthenticationController : ControllerBase
{
    private readonly IAuthenticationService _authenticationService;

    public AuthenticationController(IAuthenticationService authenticationService) =>
        _authenticationService = authenticationService;

    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-sensitive")]
    [ProducesResponseType<AuthenticationResponseDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AuthenticationResponseDto>> Register(
        RegisterRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _authenticationService.RegisterAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-sensitive")]
    [ProducesResponseType<AuthenticationResponseDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthenticationResponseDto>> Login(
        LoginRequestDto request, CancellationToken cancellationToken) =>
        Ok(await _authenticationService.LoginAsync(request, cancellationToken));

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-sensitive")]
    [ProducesResponseType<AuthenticationResponseDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthenticationResponseDto>> Refresh(
        RefreshTokenRequestDto request, CancellationToken cancellationToken) =>
        Ok(await _authenticationService.RefreshAsync(request.RefreshToken, cancellationToken));

    [HttpPost("revoke")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Revoke(
        RefreshTokenRequestDto request, CancellationToken cancellationToken)
    {
        await _authenticationService.RevokeAsync(request.RefreshToken, cancellationToken);
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<IActionResult> Current(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        return Ok(await _authenticationService.GetCurrentUserAsync(userId, cancellationToken));
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequestDto request, CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        await _authenticationService.ChangePasswordAsync(userId, request, cancellationToken);
        return NoContent();
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-sensitive")]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequestDto request, CancellationToken cancellationToken)
    {
        await _authenticationService.ForgotPasswordAsync(request, cancellationToken);
        return Accepted(new { message = "If an account is eligible, password reset instructions will be sent." });
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting("auth-sensitive")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequestDto request, CancellationToken cancellationToken)
    {
        await _authenticationService.ResetPasswordAsync(request, cancellationToken);
        return NoContent();
    }
}
