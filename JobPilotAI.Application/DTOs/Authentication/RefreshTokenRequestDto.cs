using System.ComponentModel.DataAnnotations;

namespace JobPilotAI.Application.DTOs.Authentication;

public sealed class RefreshTokenRequestDto
{
    [Required]
    public string RefreshToken { get; init; } = string.Empty;
}
