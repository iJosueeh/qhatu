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
        UPDATE products AS p
        SET stock = p.stock - @qty,
            status = CASE WHEN p.stock - @qty = 0 THEN 'OutOfStock' ELSE p.status END
        WHERE p.id = @id
          AND p.university_id = @university_id
          AND p.status = 'Active'
          AND p.stock >= @qty
        RETURNING p.stock, p.price, p.category_id;
        """;

    private const string RestoreSql = """
        UPDATE products AS p
        SET stock = p.stock + @qty,
            status = CASE WHEN p.status = 'OutOfStock' THEN 'Active' ELSE p.status END
        WHERE p.id = @id
          AND p.university_id = @university_id
          AND p.status <> 'Deleted'
        RETURNING p.category_id, p.campus_id, p.stock, p.status;
        """;

    /// <inheritdoc />
    public async Task<IReadOnlyList<DecrementedProductResult>> TryDecrementStockAsync(
        Guid universityId,
        IReadOnlyList<(Guid ProductId, int Quantity)> items,
        CancellationToken ct)
    {
        var (conn, tx) = await GetOpenTransactionAsync(ct);
        var results = new List<DecrementedProductResult>(items.Count);

        foreach (var (productId, quantity) in items.OrderBy(i => i.ProductId))
        {
            await using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = DecrementSql;
            AddParam(cmd, "id", productId);
            AddParam(cmd, "university_id", universityId);
            AddParam(cmd, "qty", quantity);

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct))
            {
                throw new ConflictException(
                    "INSUFFICIENT_STOCK",
                    "No hay stock suficiente o el producto ya no está disponible para completar tu pedido.");
            }

            var remainingStock = reader.GetInt32(0);
            var price = Money.Positive(reader.GetDecimal(1));
            var categoryId = reader.GetGuid(2);

            results.Add(new DecrementedProductResult(productId, quantity, price, remainingStock, categoryId));
        }

        return results;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RestoredProductResult>> RestoreStockAsync(
        Guid universityId,
        IReadOnlyList<(Guid ProductId, int Quantity)> items,
        CancellationToken ct)
    {
        var (conn, tx) = await GetOpenTransactionAsync(ct);
        var results = new List<RestoredProductResult>(items.Count);

        foreach (var (productId, quantity) in items.OrderBy(i => i.ProductId))
        {
            await using var cmd = conn.CreateCommand();
            cmd.Transaction = tx;
            cmd.CommandText = RestoreSql;
            AddParam(cmd, "id", productId);
            AddParam(cmd, "university_id", universityId);
            AddParam(cmd, "qty", quantity);

            await using var reader = await cmd.ExecuteReaderAsync(ct);
            if (await reader.ReadAsync(ct))
            {
                results.Add(new RestoredProductResult(
                    productId,
                    reader.GetGuid(0),
                    reader.GetGuid(1),
                    reader.GetInt32(2),
                    reader.GetString(3)));
            }
        }

        return results;
    }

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
