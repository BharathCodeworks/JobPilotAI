namespace JobPilotAI.Application.Exceptions;

public sealed class ExternalProviderException(string serviceName) : Exception($"{serviceName} provider request failed.");

public sealed class ExternalProviderRateLimitException(string serviceName) : Exception($"{serviceName} rate limit was reached. Try again later.");
