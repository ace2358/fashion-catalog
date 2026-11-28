namespace FashionCatalog.Application.Common.Exceptions;

/// <summary>The requested resource does not exist (or is soft-deleted). Maps to 404.</summary>
public sealed class NotFoundException(string code, string message) : AppException(code, message);
