using JobPilotAI.Application.DTOs.Ai;

namespace JobPilotAI.Application.Interfaces;

public interface IAiService
{
    Task<AiResponseDto> ExecuteAsync(AiRequestDto request, CancellationToken cancellationToken = default);
}
