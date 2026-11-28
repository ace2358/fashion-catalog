namespace FashionCatalog.Application.Common.Errors;

/// <summary>
/// Stable, machine-readable error codes sent in ProblemDetails "code". The front-end switches on these,
/// so never change an existing value. Format: "area.reason".
/// </summary>
public static class ErrorCodes
{
    // Generic codes used by the GlobalExceptionHandler.
    public const string ValidationFailed = "validation.failed";
    public const string ConcurrencyConflict = "request.concurrency_conflict";
    public const string UniqueViolation = "db.unique_violation";
    public const string CheckViolation = "db.check_violation";
    public const string InternalError = "server.internal_error";
}
