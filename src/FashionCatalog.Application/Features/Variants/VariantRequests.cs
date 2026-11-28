namespace FashionCatalog.Application.Features.Variants;

// POST /products/{id}/variants reuses Products.CreateVariantRequest (same fields and rules as on product create).

/// <summary>
/// Body of PUT /products/{productId}/variants/{variantId}. The SKU cannot change (SKUs are never reused)
/// and stock only changes through stock adjustments.
/// </summary>
public sealed record UpdateVariantRequest(string Size, string Color, decimal Price, bool IsActive)
{
    public UpdateVariantRequest Normalize() => this with
    {
        Size = Size.Trim().ToUpperInvariant(),
        Color = Color.Trim(),
    };
}

/// <summary>Body of POST /variants/{variantId}/stock-adjustments, e.g. { "delta": -2, "reason": "Order #1001" }.</summary>
public sealed record StockAdjustmentRequest(int Delta, string Reason)
{
    public StockAdjustmentRequest Normalize() => this with { Reason = Reason.Trim() };
}

public sealed record StockAdjustmentResponse(Guid VariantId, int Stock);
