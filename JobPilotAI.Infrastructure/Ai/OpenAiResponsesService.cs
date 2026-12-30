using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using JobPilotAI.Application.DTOs.Ai;
using JobPilotAI.Application.Exceptions;
using JobPilotAI.Application.Interfaces;

namespace JobPilotAI.Infrastructure.Ai;

public sealed class OpenAiResponsesService : IAiService
{
    private readonly HttpClient _http;
    private readonly IConfiguration _configuration;
    public OpenAiResponsesService(HttpClient http, IConfiguration configuration) { _http = http; _configuration = configuration; }

    public async Task<AiResponseDto> ExecuteAsync(AiRequestDto request, CancellationToken cancellationToken = default)
    {
        var key = _configuration["OpenAI:ApiKey"];
        if (string.IsNullOrWhiteSpace(key)) throw new ExternalServiceNotConfiguredException("OpenAI");
        var model = _configuration["OpenAI:Model"] ?? "gpt-4.1-mini";
        var prompt = $"Perform this job-search assistance task: {request.Operation}. Return a clear, structured response. Use only information present in the supplied content and context; state when information is missing.\n\nCONTENT:\n{request.Content}\n\nCONTEXT:\n{request.Context ?? "(none)"}";
        using var message = new HttpRequestMessage(HttpMethod.Post, "https://api.openai.com/v1/responses");
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", key);
        message.Content = new StringContent(JsonSerializer.Serialize(new { model, input = prompt }), Encoding.UTF8, "application/json");
        using var response = await _http.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (response.StatusCode == HttpStatusCode.TooManyRequests) throw new ExternalProviderRateLimitException("OpenAI");
        if (!response.IsSuccessStatusCode) throw new ExternalProviderException("OpenAI");
        using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var json = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var output = new StringBuilder();
        if (json.RootElement.TryGetProperty("output", out var blocks))
            foreach (var block in blocks.EnumerateArray())
                if (block.TryGetProperty("content", out var contents))
                    foreach (var content in contents.EnumerateArray())
                        if (content.TryGetProperty("text", out var text)) output.AppendLine(text.GetString());
        if (output.Length == 0) throw new InvalidOperationException("The AI provider returned no text output.");
        return new AiResponseDto(request.Operation, output.ToString().Trim(), false);
    }
}

public sealed class MockAiService : IAiService
{
    public Task<AiResponseDto> ExecuteAsync(AiRequestDto request, CancellationToken cancellationToken = default) =>
        Task.FromResult(new AiResponseDto(request.Operation, $"Development mock response for '{request.Operation}'. Configure OpenAI to get a provider-generated result. Input length: {request.Content.Length} characters.", true));
}
