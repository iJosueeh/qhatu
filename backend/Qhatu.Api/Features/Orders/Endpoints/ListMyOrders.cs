using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Qhatu.Api.Common;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Extensions;
using Qhatu.Api.Features.Orders.Contracts;
using Qhatu.Api.Features.Orders.Queries;

namespace Qhatu.Api.Features.Orders.Endpoints;

/// <summary>Lista los pedidos del estudiante autenticado como comprador o vendedor.</summary>
public sealed class ListMyOrders : IEndpoint
{
    /// <inheritdoc />
    public static void Map(IEndpointRouteBuilder app) =>
        app.MapGet("/api/orders", HandleAsync)
            .WithTags("Orders")
            .WithName("ListMyOrders")
            .WithSummary("Lista los pedidos del estudiante autenticado")
            .RequireAuthorization(AuthExtensions.AuthenticatedStudentPolicy);

    private static async Task<Results<Ok<PagedResponse<OrderSummaryResponse>>, UnauthorizedHttpResult>> HandleAsync(
        ClaimsPrincipal principal,
        IOrderQueries queries,
        string? role = null,
        OrderStatus? status = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default)
    {
        if (!principal.TryGetStudentContext(out var student))
        {
            return TypedResults.Unauthorized();
        }

        return TypedResults.Ok(await queries.ListMyOrdersAsync(student.UserId, role, status, page, pageSize, ct));
    }
}
