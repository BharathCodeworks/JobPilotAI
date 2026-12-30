namespace JobPilotAI.Application.DTOs.Jobs;

public sealed record JobSourceStatusDto(string Name, bool IsConfigured, bool IsMock, string Status);
public sealed record JobIngestionResultDto(string Provider, bool Succeeded, int Added, int Duplicates, string? Error);
