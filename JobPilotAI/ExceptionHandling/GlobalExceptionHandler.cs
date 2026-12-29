using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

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
        var isConflict = exception is InvalidOperationException;
        var statusCode = isConflict ? StatusCodes.Status409Conflict : StatusCodes.Status500InternalServerError;

        if (isConflict)
            _logger.LogWarning(exception, "A candidate operation could not be completed.");
        else
            _logger.LogError(exception, "An unexpected error occurred while handling the request.");

        httpContext.Response.StatusCode = statusCode;
        await _problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Status = statusCode,
                Title = isConflict ? "Conflict" : "An unexpected error occurred.",
                Detail = isConflict ? exception.Message : "An unexpected server error occurred.",
                Instance = httpContext.Request.Path
            },
            Exception = exception
        });
        return true;
    }
}
