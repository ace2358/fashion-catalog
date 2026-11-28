namespace FashionCatalog.Application.Common.Exceptions;

/// <summary>
/// Base class for expected errors that the API turns into a 4xx ProblemDetails.
/// <see cref="Code"/> is a stable, machine-readable id (e.g. "stock.insufficient") for the UI.
/// </summary>
public abstract class AppException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;

    /// <summary>Extra values copied into the ProblemDetails (e.g. currentStock).</summary>
    public IReadOnlyDictionary<string, object?> Extensions { get; init; } = new Dictionary<string, object?>();
}
