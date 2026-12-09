using Qhatu.Api.Domain.Exceptions;

namespace Qhatu.Api.Domain.ValueObjects;

/// <summary>Bloque horario recurrente válido (EndTime > StartTime).</summary>
public readonly record struct TimeSlot
{
    /// <summary>Hora de inicio.</summary>
    public TimeOnly StartTime { get; }

    /// <summary>Hora de fin.</summary>
    public TimeOnly EndTime { get; }

    /// <summary>Construye y valida el bloque horario.</summary>
    public TimeSlot(TimeOnly startTime, TimeOnly endTime)
    {
        if (endTime <= startTime)
        {
            throw new ValidationDomainException(
                "INVALID_TIME_SLOT",
                "La hora de fin debe ser posterior a la hora de inicio.");
        }

        StartTime = startTime;
        EndTime = endTime;
    }

    /// <summary>Verifica si un instante en hora local está contenido dentro del bloque.</summary>
    public bool Contains(TimeOnly start, TimeOnly end) =>
        start >= StartTime && end <= EndTime && end > start;
}
