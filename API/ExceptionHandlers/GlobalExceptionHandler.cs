using System.Globalization;
using BackBase.Application.Constants;
using BackBase.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace BackBase.API.ExceptionHandlers;

internal sealed class GlobalExceptionHandler : IExceptionHandler
{
    private const string AuthenticationFailedTitle = "Authentication Failed";
    private const string ForbiddenTitle = "Forbidden";
    private const string NotFoundTitle = "Not Found";
    private const string ConflictTitle = "Conflict";
    private const string ValidationFailedTitle = "Validation Failed";
    private const string ServerErrorTitle = "Server Error";
    private const string RetryAfterSecondsExtensionKey = "retryAfterSeconds";
    private const string StackTraceExtensionKey = "stackTrace";
    internal const string TraceIdExtensionKey = "traceId";

    private readonly IProblemDetailsService _problemDetailsService;
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ILogger<GlobalExceptionHandler> logger,
        IHostEnvironment environment)
    {
        _problemDetailsService = problemDetailsService;
        _logger = logger;
        _environment = environment;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException)
        {
            _logger.LogInformation(exception, "Request was canceled (path: {Path})", httpContext.Request.Path);
            return true;
        }

        if (httpContext.Response.HasStarted)
        {
            return false;
        }

        ProblemDetails problem = exception switch
        {
            ValidationException ve => BuildValidationProblemDetails(ve.Errors),
            AuthenticationException ae => BuildProblemDetails(StatusCodes.Status401Unauthorized, AuthenticationFailedTitle, ae.Message),
            ForbiddenException fe => BuildProblemDetails(StatusCodes.Status403Forbidden, ForbiddenTitle, fe.Message),
            NotFoundException nfe => BuildProblemDetails(StatusCodes.Status404NotFound, NotFoundTitle, nfe.Message),
            ConflictException ce => BuildProblemDetails(StatusCodes.Status409Conflict, ConflictTitle, ce.Message),
            PvpCooldownException pce => BuildPvpCooldownProblemDetails(pce, httpContext),
            _ => BuildUnhandledProblemDetails(exception, httpContext)
        };

        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;

        if (_environment.IsDevelopment())
        {
            problem.Extensions[StackTraceExtensionKey] = exception.ToString();
        }

        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = problem
        });
    }

    private static ProblemDetails BuildProblemDetails(int status, string title, string detail) => new()
    {
        Status = status,
        Title = title,
        Detail = detail
    };

    private static ValidationProblemDetails BuildValidationProblemDetails(IDictionary<string, string[]> errors) => new(errors)
    {
        Status = StatusCodes.Status400BadRequest,
        Title = ValidationFailedTitle
    };

    private static ProblemDetails BuildPvpCooldownProblemDetails(PvpCooldownException exception, HttpContext httpContext)
    {
        var retryAfterSeconds = (int)Math.Ceiling(exception.Remaining.TotalSeconds);
        httpContext.Response.Headers.RetryAfter = retryAfterSeconds.ToString(CultureInfo.InvariantCulture);

        var problem = BuildProblemDetails(StatusCodes.Status409Conflict, ConflictTitle, exception.Message);
        problem.Extensions[RetryAfterSecondsExtensionKey] = retryAfterSeconds;
        return problem;
    }

    private ProblemDetails BuildUnhandledProblemDetails(Exception exception, HttpContext httpContext)
    {
        _logger.LogError(exception, "Unhandled exception occurred (path: {Path})", httpContext.Request.Path);
        return BuildProblemDetails(StatusCodes.Status500InternalServerError, ServerErrorTitle, ErrorMessages.UnexpectedError);
    }
}
