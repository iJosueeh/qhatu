using System.ComponentModel.DataAnnotations;

namespace Qhatu.Api.Features.SellerAvailabilities.Contracts;

/// <summary>Bloque horario recurrente de disponibilidad de un vendedor en una sede.</summary>
public sealed record SellerAvailabilityResponse(
    Guid Id,
    Guid SellerId,
    Guid CampusId,
    string CampusName,
    short DayOfWeek,
    TimeOnly StartTime,
    TimeOnly EndTime,
    bool IsActive);

/// <summary>Solicitud para crear o actualizar un bloque horario del vendedor.</summary>
public sealed record UpsertSellerAvailabilityRequest : IValidatableObject
{
    /// <summary>Identificador opcional para actualizar un bloque existente.</summary>
    public Guid? Id { get; init; }

    /// <summary>Sede donde atiende en este bloque.</summary>
    [Required]
    public required Guid CampusId { get; init; }

    /// <summary>Día de la semana ISO (1 = Lunes .. 7 = Domingo).</summary>
    [Range(1, 7)]
    public required short DayOfWeek { get; init; }

    /// <summary>Hora de inicio en hora local Lima.</summary>
    [Required]
    public required TimeOnly StartTime { get; init; }

    /// <summary>Hora de fin en hora local Lima.</summary>
    [Required]
    public required TimeOnly EndTime { get; init; }

    /// <summary>Indica si el bloque está activo.</summary>
    public bool IsActive { get; init; } = true;

    /// <inheritdoc />
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndTime <= StartTime)
        {
            yield return new ValidationResult(
                "La hora de fin debe ser posterior a la hora de inicio.",
                [nameof(EndTime)]);
        }
    }
}
