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

    // Conditional requests (ETag / If-Match).
    public const string IfMatchRequired = "request.if_match_required";

    // Products.
    public const string ProductNotFound = "product.not_found";
    public const string ProductConcurrencyConflict = "product.concurrency_conflict";
    public const string ProductNameDuplicate = "product.name_duplicate";
    public const string ProductNoActiveVariant = "product.no_active_variant";

    // Variants and stock.
    public const string SkuDuplicate = "sku.duplicate";
    public const string VariantDuplicate = "variant.duplicate";
    public const string VariantNotFound = "variant.not_found";
    public const string VariantConcurrencyConflict = "variant.concurrency_conflict";
    public const string StockInsufficient = "stock.insufficient";

    // Images.
    public const string ImageNotFound = "image.not_found";
    public const string ImageLimitReached = "image.limit_reached";

    // Request-level errors raised by the server before our code runs (e.g. body too large).
    public const string RequestTooLarge = "request.too_large";
    public const string RequestInvalid = "request.invalid";
}
