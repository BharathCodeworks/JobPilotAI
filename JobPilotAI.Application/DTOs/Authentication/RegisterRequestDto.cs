using System.ComponentModel.DataAnnotations;

namespace JobPilotAI.Application.DTOs.Authentication;

public sealed class RegisterRequestDto
{
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; init; } = string.Empty;

    [Required, MinLength(12), MaxLength(128)]
    public string Password { get; init; } = string.Empty;
}
