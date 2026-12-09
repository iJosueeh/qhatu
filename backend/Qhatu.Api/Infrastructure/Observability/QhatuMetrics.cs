using System.Diagnostics.Metrics;

namespace Qhatu.Api.Infrastructure.Observability;

/// <summary>Métricas de negocio y pools de Qhatu.Api para OpenTelemetry.</summary>
public static class QhatuMetrics
{
    /// <summary>Nombre del Meter registrado en OpenTelemetry.</summary>
    public const string MeterName = "Qhatu.Api";

    private static readonly Meter Meter = new(MeterName, "1.0.0");

    /// <summary>Contador de órdenes creadas exitosamente.</summary>
    public static readonly Counter<long> OrdersCreated =
        Meter.CreateCounter<long>("qhatu.orders.created", description: "Número de órdenes creadas");

    /// <summary>Contador de conflictos de stock al confirmar órdenes.</summary>
    public static readonly Counter<long> StockConflicts =
        Meter.CreateCounter<long>("qhatu.orders.stock_conflicts", description: "Conflictos de stock en checkout");
}
