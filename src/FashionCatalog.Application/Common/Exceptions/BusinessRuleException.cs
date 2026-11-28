namespace FashionCatalog.Application.Common.Exceptions;

/// <summary>The request is well-formed but breaks a business rule, e.g. stock would go negative. Maps to 422.</summary>
public sealed class BusinessRuleException(string code, string message) : AppException(code, message);
