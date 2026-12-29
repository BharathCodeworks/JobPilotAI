using JobPilotAI.Application.DTOs.Authentication;
using JobPilotAI.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobPilotAI.Controllers;

[ApiController]
[AllowAnonymous]
[Route("api/auth")]
public sealed class AuthenticationController : ControllerBase
{
    private readonly IAuthenticationService _authenticationService;

    public AuthenticationController(IAuthenticationService authenticationService) =>
        _authenticationService = authenticationService;

    [HttpPost("register")]
    [ProducesResponseType<AuthenticationResponseDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<AuthenticationResponseDto>> Register(
        RegisterRequestDto request, CancellationToken cancellationToken)
    {
        var result = await _authenticationService.RegisterAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpPost("login")]
    [ProducesResponseType<AuthenticationResponseDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthenticationResponseDto>> Login(
        LoginRequestDto request, CancellationToken cancellationToken) =>
        Ok(await _authenticationService.LoginAsync(request, cancellationToken));

    [HttpPost("refresh")]
    [ProducesResponseType<AuthenticationResponseDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthenticationResponseDto>> Refresh(
        RefreshTokenRequestDto request, CancellationToken cancellationToken) =>
        Ok(await _authenticationService.RefreshAsync(request.RefreshToken, cancellationToken));

    [HttpPost("revoke")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Revoke(
        RefreshTokenRequestDto request, CancellationToken cancellationToken)
    {
        await _authenticationService.RevokeAsync(request.RefreshToken, cancellationToken);
        return NoContent();
    }
}
