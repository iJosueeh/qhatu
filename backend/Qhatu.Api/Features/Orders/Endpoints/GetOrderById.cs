using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Orders.Contracts;
using Qhatu.Api.Features.Orders.Queries;

namespace Qhatu.Api.Features.Orders.Endpoints;

/// <summary>Obtiene el detalle de un pedido (descifrando el OTP solo para el comprador).</summary>
public sealed class GetOrderById : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/api/orders/{id:guid}", HandleAsync)
            .WithTags("Orders")
            .WithName("GetOrderById")
            .WithSummary("Obtiene el detalle de un pedido del comprador o vendedor")
            .RequireAuthorization(AuthExtensions.AuthenticatedStudentPolicy);

    private static async Task<Results<Ok<OrderDetailResponse>, UnauthorizedHttpResult>> HandleAsync(
        Guid id,
        ClaimsPrincipal principal,
        HttpContext httpContext,
        IOrderQueries queries,
        CancellationToken ct)
    {
        if (!principal.TryGetStudentContext(out var student))
        {
            return TypedResults.Unauthorized();
        }

        var detail = await queries.GetByIdAsync(
            id,
            student.UserId,
            student.UniversityId,
            httpContext.Connection.RemoteIpAddress?.ToString(),
            ct);

        return TypedResults.Ok(detail);
    }
}
