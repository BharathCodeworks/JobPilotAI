using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using JobPilotAI.Application.Exceptions;
using JobPilotAI.Application.Services;
using JobPilotAI.Infrastructure.Inbox;

namespace JobPilotAI.ExceptionHandling;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(IProblemDetailsService problemDetailsService, ILogger<GlobalExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var statusCode = exception switch
        {
            InvalidCredentialsException => StatusCodes.Status401Unauthorized,
            CandidateAccessDeniedException => StatusCodes.Status403Forbidden,
            DuplicateEmailException => StatusCodes.Status409Conflict,
            DuplicateJobException => StatusCodes.Status409Conflict,
            RegistrationRejectedException => StatusCodes.Status400BadRequest,
            KeyNotFoundException => StatusCodes.Status404NotFound,
            ArgumentException => StatusCodes.Status400BadRequest,
            ExternalServiceNotConfiguredException => StatusCodes.Status503ServiceUnavailable,
            ExternalProviderException => StatusCodes.Status502BadGateway,
            ExternalProviderRateLimitException => StatusCodes.Status429TooManyRequests,
            GmailApiException { StatusCode: System.Net.HttpStatusCode.TooManyRequests } => StatusCodes.Status429TooManyRequests,
            WhatsAppApiException { StatusCode: StatusCodes.Status429TooManyRequests } => StatusCodes.Status429TooManyRequests,
            GmailApiException => StatusCodes.Status502BadGateway,
            WhatsAppApiException => StatusCodes.Status502BadGateway,
            ResumeValidationException => StatusCodes.Status400BadRequest,
            InvalidOperationException => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status500InternalServerError
        };
        var isExpected = statusCode != StatusCodes.Status500InternalServerError;
        var detail = isExpected ? exception.Message : "An unexpected server error occurred.";

        if (isExpected)
            _logger.LogInformation("Request rejected with status {StatusCode}: {ErrorType}", statusCode, exception.GetType().Name);
        else
            _logger.LogError(exception, "An unexpected error occurred while handling the request.");

        httpContext.Response.StatusCode = statusCode;
        await _problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = statusCode switch
                {
                    StatusCodes.Status401Unauthorized => "Unauthorized",
                    StatusCodes.Status403Forbidden => "Forbidden",
                    StatusCodes.Status409Conflict => "Conflict",
                    StatusCodes.Status400BadRequest => "Bad Request",
                    StatusCodes.Status404NotFound => "Not Found",
                    StatusCodes.Status503ServiceUnavailable => "Service Unavailable",
                    StatusCodes.Status502BadGateway => "Bad Gateway",
                    StatusCodes.Status429TooManyRequests => "Too Many Requests",
                    _ => "An unexpected error occurred."
                },
                Detail = detail,
                Instance = httpContext.Request.Path
            },
            Exception = exception
        });
        return true;
    }
}
