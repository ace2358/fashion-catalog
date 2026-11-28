namespace FashionCatalog.Application.Common.Exceptions;

/// <summary>The request clashes with existing data, e.g. a duplicate SKU. Maps to 409.</summary>
public sealed class ConflictException(string code, string message) : AppException(code, message);
