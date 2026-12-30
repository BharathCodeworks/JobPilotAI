using System.ComponentModel.DataAnnotations;

namespace JobPilotAI.Application.DTOs.Ai;

public sealed class AiRequestDto
{
    [StringLength(100, MinimumLength = 2)] public string Operation { get; init; } = string.Empty;
    [Required, StringLength(100000, MinimumLength = 10)] public string Content { get; init; } = string.Empty;
    [StringLength(30000)] public string? Context { get; init; }
}
public sealed record AiResponseDto(string Operation, string Result, bool IsMock);
