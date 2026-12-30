using System.ComponentModel.DataAnnotations;

namespace JobPilotAI.Application.DTOs.Authentication;

public sealed class ChangePasswordRequestDto
{
    [Required, MaxLength(128)] public string CurrentPassword { get; init; } = string.Empty;
    [Required, MinLength(12), MaxLength(128)] public string NewPassword { get; init; } = string.Empty;
}

public sealed class ForgotPasswordRequestDto
{
    [Required, EmailAddress, MaxLength(256)] public string Email { get; init; } = string.Empty;
}

public sealed class ResetPasswordRequestDto
{
    [Required, EmailAddress, MaxLength(256)] public string Email { get; init; } = string.Empty;
    [Required] public string Token { get; init; } = string.Empty;
    [Required, MinLength(12), MaxLength(128)] public string NewPassword { get; init; } = string.Empty;
}

public sealed record CurrentUserDto(string Id, string Email, IReadOnlyList<string> Roles);
