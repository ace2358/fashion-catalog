using FashionCatalog.Application.Common.Errors;
using FashionCatalog.Application.Common.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FashionCatalog.Api.Middleware;

/// <summary>
/// The single place where exceptions become HTTP responses. Every error is a ProblemDetails
/// (RFC 9457) with a stable "code"; traceId and instance are added in Program.cs for all problems.
/// Database messages and stack traces are never sent to the client.
/// </summary>
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetailsService,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception switch
        {
            ValidationException ex => CreateValidationProblem(ex),
            NotFoundException ex => CreateProblem(StatusCodes.Status404NotFound, "Not Found", ex),
            ConflictException ex => CreateProblem(StatusCodes.Status409Conflict, "Conflict", ex),
            BusinessRuleException ex => CreateProblem(StatusCodes.Status422UnprocessableEntity, "Business rule violated", ex),
            PreconditionFailedException ex => CreateProblem(StatusCodes.Status412PreconditionFailed, "Precondition Failed", ex),
            PreconditionRequiredException ex => CreateProblem(StatusCodes.Status428PreconditionRequired, "Precondition Required", ex),

            // Raised by the server itself, e.g. a body over the size limit (413) or a broken request.
            BadHttpRequestException { StatusCode: StatusCodes.Status413PayloadTooLarge } => CreateProblem(
                StatusCodes.Status413PayloadTooLarge, "Payload Too Large",
                ErrorCodes.RequestTooLarge, "The request body is too large."),
            BadHttpRequestException ex => CreateProblem(ex.StatusCode, "Bad Request",
                ErrorCodes.RequestInvalid, "The request could not be read."),

            // Backstops: services should normally turn these into the exceptions above.
            DbUpdateConcurrencyException => CreateProblem(StatusCodes.Status412PreconditionFailed, "Precondition Failed",
                ErrorCodes.ConcurrencyConflict, "The resource was changed by another request. Reload it and try again."),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } } =>
                CreateProblem(StatusCodes.Status409Conflict, "Conflict",
                    ErrorCodes.UniqueViolation, "A record with the same unique value already exists."),
            DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.CheckViolation } } =>
                CreateProblem(StatusCodes.Status422UnprocessableEntity, "Business rule violated",
                    ErrorCodes.CheckViolation, "The change breaks a data rule (for example, a negative price or stock)."),

            _ => CreateProblem(StatusCodes.Status500InternalServerError, "Internal Server Error",
                ErrorCodes.InternalError, "An unexpected error occurred."),
        };

        var status = problem.Status!.Value;
        if (status >= StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception for {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            logger.LogInformation("Request failed with {StatusCode} {ErrorCode}", status, problem.Extensions["code"]);
        }

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }

    private static ProblemDetails CreateProblem(int status, string title, AppException exception)
    {
        var problem = CreateProblem(status, title, exception.Code, exception.Message);
        foreach (var (key, value) in exception.Extensions)
        {
            problem.Extensions[key] = value;
        }

        return problem;
    }

    private static ProblemDetails CreateProblem(int status, string title, string code, string detail) => new()
    {
        Status = status,
        Title = title,
        Detail = detail,
        Extensions = { ["code"] = code },
    };

    private static ValidationProblemDetails CreateValidationProblem(ValidationException exception)
    {
        // "Variants[1].Price" -> "variants[1].price", matching the camelCase JSON the client sent.
        var errors = exception.Errors
            .GroupBy(failure => ToCamelCasePath(failure.PropertyName))
            .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).ToArray());

        return new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "One or more validation errors occurred.",
            Detail = "See the errors property for details.",
            Extensions = { ["code"] = ErrorCodes.ValidationFailed },
        };
    }

    private static string ToCamelCasePath(string propertyName) =>
        string.Join('.', propertyName.Split('.')
            .Select(segment => segment.Length == 0 ? segment : char.ToLowerInvariant(segment[0]) + segment[1..]));
}
