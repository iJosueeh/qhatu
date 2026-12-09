using Qhatu.Api.Domain.Enums;

namespace Qhatu.Api.Features.Universities.Contracts;

/// <summary>Información pública de una universidad habilitada.</summary>
public sealed record UniversityResponse(
    Guid Id,
    string Name,
    string Acronym,
    IReadOnlyList<string> AllowedDomains);

/// <summary>Sede universitaria disponible para entregas.</summary>
public sealed record CampusResponse(
    Guid Id,
    Guid UniversityId,
    string Name,
    string Address);

/// <summary>Punto de encuentro seguro dentro del campus.</summary>
public sealed record MeetingPointResponse(
    Guid Id,
    Guid CampusId,
    string Code,
    string Name,
    string Reference);

/// <summary>Categoría de producto, material académico o servicio.</summary>
public sealed record CategoryResponse(
    Guid Id,
    string Name,
    string Slug,
    CategoryType Type);
