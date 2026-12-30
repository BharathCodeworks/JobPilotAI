namespace JobPilotAI.Application.Exceptions;

public sealed class ExternalServiceNotConfiguredException(string serviceName) : Exception($"{serviceName} is not configured.");
