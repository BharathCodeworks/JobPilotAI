using JobPilotAI.Application.DTOs.Authentication;

namespace JobPilotAI.Application.Interfaces;

public interface IAuthenticationService
{
    Task<AuthenticationResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default);
    Task<AuthenticationResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default);
    Task<AuthenticationResponseDto> RefreshAsync(string refreshToken, CancellationToken cancellationToken = default);
    Task RevokeAsync(string refreshToken, CancellationToken cancellationToken = default);
}
