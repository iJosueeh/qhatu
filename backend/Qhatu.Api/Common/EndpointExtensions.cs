using Qhatu.Api.Features.Account;
using Qhatu.Api.Features.Appointments.Endpoints;
using Qhatu.Api.Features.Auth;
using Qhatu.Api.Features.Campuses;
using Qhatu.Api.Features.Cart.Endpoints;
using Qhatu.Api.Features.Categories;
using Qhatu.Api.Features.Favorites.Endpoints;
using Qhatu.Api.Features.Infrastructure;
using Qhatu.Api.Features.MeetingPoints;
using Qhatu.Api.Features.Orders.Endpoints;
using Qhatu.Api.Features.Products.Endpoints;
using Qhatu.Api.Features.SellerAvailabilities.Endpoints;
using Qhatu.Api.Features.Universities;

namespace Qhatu.Api.Common;

/// <summary>Registro centralizado de endpoints REPR en WebApplication.</summary>
public static class EndpointExtensions
{
    /// <summary>Mapea todos los módulos de endpoints habilitados para la fase actual.</summary>
    public static WebApplication MapQhatuEndpoints(this WebApplication app)
    {
        app.MapEndpoint<HealthEndpoints>()
           .MapEndpoint<ListUniversities>()
           .MapEndpoint<ListCampusesByUniversity>()
           .MapEndpoint<ListMeetingPointsByCampus>()
           .MapEndpoint<ListCategories>()
           .MapEndpoint<Register>()
           .MapEndpoint<VerifyEmail>()
           .MapEndpoint<Login>()
           .MapEndpoint<Refresh>()
           .MapEndpoint<Logout>()
           .MapEndpoint<ForgotPassword>()
           .MapEndpoint<ResetPassword>()
           .MapEndpoint<Me>()
           .MapEndpoint<ExportAccountData>()
           .MapEndpoint<UpdateProfile>()
           .MapEndpoint<DeleteAccount>()
           .MapEndpoint<ListProducts>()
           .MapEndpoint<GetProductById>()
           .MapEndpoint<CreateProduct>()
           .MapEndpoint<UpdateProduct>()
           .MapEndpoint<DeleteProduct>()
           .MapEndpoint<GetPresignedUploadUrl>()
           .MapEndpoint<ConfirmProductImage>()
           .MapEndpoint<ListFavorites>()
           .MapEndpoint<AddFavorite>()
           .MapEndpoint<RemoveFavorite>()
           .MapEndpoint<GetCart>()
           .MapEndpoint<UpsertCartItem>()
           .MapEndpoint<RemoveCartItem>()
           .MapEndpoint<GetSellerAvailabilities>()
           .MapEndpoint<UpsertSellerAvailability>()
           .MapEndpoint<CreateOrder>()
           .MapEndpoint<ListMyOrders>()
           .MapEndpoint<GetOrderById>()
           .MapEndpoint<ConfirmAppointment>()
           .MapEndpoint<CompleteAppointmentOtp>()
           .MapEndpoint<ReportNoShow>();

        return app;
    }

    /// <summary>Helper genérico para mapear un endpoint que implementa <see cref="IEndpoint"/>.</summary>
    public static IEndpointRouteBuilder MapEndpoint<TEndpoint>(this IEndpointRouteBuilder app)
        where TEndpoint : IEndpoint
    {
        TEndpoint.Map(app);
        return app;
    }
}
