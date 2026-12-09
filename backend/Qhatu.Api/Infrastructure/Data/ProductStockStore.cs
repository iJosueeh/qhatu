using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using Qhatu.Api.Domain.Exceptions;
using Qhatu.Api.Domain.ValueObjects;

namespace Qhatu.Api.Infrastructure.Data;

/// <summary>Resultado del descuento atómico de stock para una línea de pedido.</summary>
public sealed record DecrementedProductResult(
    Guid ProductId,
    int Quantity,
    Money UnitPrice,
    int RemainingStock,
    Guid CategoryId);

/// <summary>Resultado de la restauración atómica de stock tras un NoShow/cancelación.</summary>
public sealed record RestoredProductResult(
    Guid ProductId,
    Guid CategoryId,
    Guid CampusId,
    int NewStock,
    string NewStatus);

/// <summary>Seam SQL atómico anti-deadlock para descuento y restauración de stock en PostgreSQL 17.</summary>
public interface IProductStockStore
{
    /// <summary>
    /// Descuenta stock atómicamente ordenando por <c>product_id</c> dentro de la transacción activa.
    /// Lanza <see cref="ConflictException"/> si algún producto no está activo o no tiene stock suficiente.
    /// </summary>
    Task<IReadOnlyList<DecrementedProductResult>> TryDecrementStockAsync(
        Guid universityId,
        IReadOnlyList<(Guid ProductId, int Quantity)> items,
        CancellationToken ct);

    /// <summary>Restaura stock atómicamente tras un NoShow reactivando productos <c>OutOfStock</c>.</summary>
    Task<IReadOnlyList<RestoredProductResult>> RestoreStockAsync(
        Guid universityId,
        IReadOnlyList<(Guid ProductId, int Quantity)> items,
        CancellationToken ct);
}

/// <inheritdoc cref="IProductStockStore" />
public sealed class ProductStockStore(QhatuDbContext db) : IProductStockStore
{
    private const string DecrementSql = """
        WITH requested AS (
            SELECT u.id, u.qty
            FROM unnest(@ids, @qtys) AS u(id, qty)
            ORDER BY u.id
        )
        UPDATE products AS p
        SET stock = p.stock - r.qty,
            status = CASE WHEN p.stock - r.qty = 0 THEN 'OutOfStock' ELSE p.status END
        FROM requested AS r
        WHERE p.id = r.id
          AND p.university_id = @university_id
          AND p.status = 'Active'
          AND p.stock >= r.qty
        RETURNING p.id, r.qty, p.stock, p.price, p.category_id;
        """;

    private const string RestoreSql = """
        WITH requested AS (
            SELECT u.id, u.qty
            FROM unnest(@ids, @qtys) AS u(id, qty)
            ORDER BY u.id
        )
        UPDATE products AS p
        SET stock = p.stock + r.qty,
            status = CASE WHEN p.status = 'OutOfStock' THEN 'Active' ELSE p.status END
        FROM requested AS r
        WHERE p.id = r.id
          AND p.university_id = @university_id
          AND p.status <> 'Deleted'
        RETURNING p.id, p.category_id, p.campus_id, p.stock, p.status;
        """;

    /// <inheritdoc />
    public async Task<IReadOnlyList<DecrementedProductResult>> TryDecrementStockAsync(
        Guid universityId,
        IReadOnlyList<(Guid ProductId, int Quantity)> items,
        CancellationToken ct)
    {
        if (items.Count == 0)
        {
            return [];
        }

        var ordered = NormalizeAndOrderItems(items);
        var ids = ordered.Select(i => i.ProductId).ToArray();
        var qtys = ordered.Select(i => i.Quantity).ToArray();

        var (conn, tx) = await GetOpenTransactionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = DecrementSql;
        AddParam(cmd, "ids", ids);
        AddParam(cmd, "qtys", qtys);
        AddParam(cmd, "university_id", universityId);

        var results = new List<DecrementedProductResult>(ordered.Count);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var productId = reader.GetGuid(0);
            var quantity = reader.GetInt32(1);
            var remainingStock = reader.GetInt32(2);
            var price = Money.Positive(reader.GetDecimal(3));
            var categoryId = reader.GetGuid(4);

            results.Add(new DecrementedProductResult(productId, quantity, price, remainingStock, categoryId));
        }

        if (results.Count != ordered.Count)
        {
            throw new ConflictException(
                "INSUFFICIENT_STOCK",
                "No hay stock suficiente o el producto ya no está disponible para completar tu pedido.");
        }

        return results;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RestoredProductResult>> RestoreStockAsync(
        Guid universityId,
        IReadOnlyList<(Guid ProductId, int Quantity)> items,
        CancellationToken ct)
    {
        if (items.Count == 0)
        {
            return [];
        }

        var ordered = NormalizeAndOrderItems(items);
        var ids = ordered.Select(i => i.ProductId).ToArray();
        var qtys = ordered.Select(i => i.Quantity).ToArray();

        var (conn, tx) = await GetOpenTransactionAsync(ct);
        await using var cmd = conn.CreateCommand();
        cmd.Transaction = tx;
        cmd.CommandText = RestoreSql;
        AddParam(cmd, "ids", ids);
        AddParam(cmd, "qtys", qtys);
        AddParam(cmd, "university_id", universityId);

        var results = new List<RestoredProductResult>(ordered.Count);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            results.Add(new RestoredProductResult(
                reader.GetGuid(0),
                reader.GetGuid(1),
                reader.GetGuid(2),
                reader.GetInt32(3),
                reader.GetString(4)));
        }

        return results;
    }

    private static List<(Guid ProductId, int Quantity)> NormalizeAndOrderItems(
        IReadOnlyList<(Guid ProductId, int Quantity)> items) =>
        items
            .GroupBy(i => i.ProductId)
            .Select(g => (ProductId: g.Key, Quantity: g.Sum(x => x.Quantity)))
            .OrderBy(i => i.ProductId)
            .ToList();

    private async Task<(NpgsqlConnection Connection, NpgsqlTransaction Transaction)> GetOpenTransactionAsync(CancellationToken ct)
    {
        var currentTx = db.Database.CurrentTransaction
            ?? throw new InvalidOperationException("Se requiere una transacción activa para actualizar stock atómicamente.");

        var conn = (NpgsqlConnection)db.Database.GetDbConnection();
        if (conn.State != ConnectionState.Open)
        {
            await conn.OpenAsync(ct);
        }

        return (conn, (NpgsqlTransaction)currentTx.GetDbTransaction());
    }

    private static void AddParam<T>(NpgsqlCommand cmd, string name, T value)
    {
        var param = cmd.CreateParameter();
        param.ParameterName = name;
        param.Value = value!;
        cmd.Parameters.Add(param);
    }
}
