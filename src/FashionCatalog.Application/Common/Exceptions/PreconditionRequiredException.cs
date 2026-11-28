namespace FashionCatalog.Application.Common.Exceptions;

/// <summary>An update was sent without the required If-Match header. Maps to 428.</summary>
public sealed class PreconditionRequiredException(string code, string message) : AppException(code, message);
