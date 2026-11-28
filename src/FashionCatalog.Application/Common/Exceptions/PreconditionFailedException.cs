namespace FashionCatalog.Application.Common.Exceptions;

/// <summary>The If-Match ETag is stale: someone else changed the resource first. Maps to 412.</summary>
public sealed class PreconditionFailedException(string code, string message) : AppException(code, message);
