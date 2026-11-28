using FashionCatalog.Application.Abstractions;
using Microsoft.EntityFrameworkCore;

namespace FashionCatalog.Infrastructure.Persistence;

/// <summary>
/// Why this is safe under concurrency: the check (stock + delta >= 0) and the write happen in ONE UPDATE.
/// PostgreSQL locks the row while updating; a second concurrent UPDATE on the same row waits, then re-checks
/// the WHERE clause against the newly committed stock. So two requests can never both take the last item,
/// and there is no read-then-write gap. The CHECK (stock >= 0) constraint is the backstop.
/// </summary>
internal sealed class StockWriter(AppDbContext dbContext) : IStockWriter
{
    public async Task<StockWriteResult?> TryAdjustAsync(Guid variantId, int delta, CancellationToken cancellationToken)
    {
        // FormattableString: EF turns {delta} and {variantId} into SQL parameters (no string concatenation).
        // Raw SQL ignores EF's global query filters, so the soft-delete rule is written out (EXISTS).
        // The RETURNING columns are mapped to StockWriteResult by name (snake_case, like every other column).
        var rows = await dbContext.Database.SqlQuery<StockWriteResult>($"""
            UPDATE product_variants AS v
            SET stock = v.stock + {delta}
            WHERE v.id = {variantId}
              AND v.stock + {delta} >= 0
              AND EXISTS (SELECT 1 FROM products AS p WHERE p.id = v.product_id AND p.deleted_at IS NULL)
            RETURNING v.product_id, v.stock
            """).ToListAsync(cancellationToken);

        return rows.Count == 0 ? null : rows[0];
    }
}
