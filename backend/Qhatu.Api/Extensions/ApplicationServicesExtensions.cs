using Qhatu.Api.Features.Account.Queries;
using Qhatu.Api.Features.Account.UseCases;
using Qhatu.Api.Features.Appointments.UseCases;
using Qhatu.Api.Features.Auth.UseCases;
using Qhatu.Api.Features.Cart.Queries;
using Qhatu.Api.Features.Cart.UseCases;
using Qhatu.Api.Features.Favorites.Queries;
using Qhatu.Api.Features.Favorites.UseCases;
using Qhatu.Api.Features.Orders.Queries;
using Qhatu.Api.Features.Orders.UseCases;
using Qhatu.Api.Features.Products.Queries;
using Qhatu.Api.Features.Products.UseCases;
using Qhatu.Api.Features.SellerAvailabilities.Queries;
using Qhatu.Api.Features.SellerAvailabilities.UseCases;
using Qhatu.Api.Features.Universities.Queries;
using Qhatu.Api.Infrastructure.Data;

namespace Qhatu.Api.Extensions;

/// <summary>Registro de módulos de aplicación (Queries y Casos de Uso).</summary>
public static class ApplicationServicesExtensions
{
    /// <summary>Registra el runner transaccional RLS, queries y casos de uso por módulo.</summary>
    public static IServiceCollection AddQhatuApplicationServices(this IServiceCollection services)
    {
        services.AddScoped<ITenantTransactionRunner, TenantTransactionRunner>();
        services.AddScoped<IProductStockStore, ProductStockStore>();
        services.AddScoped<IMasterQueries, MasterQueries>();

        // Auth (1 caso de uso por acción)
        services.AddScoped<IRegisterUseCase, RegisterUseCase>();
        services.AddScoped<IVerifyEmailUseCase, VerifyEmailUseCase>();
        services.AddScoped<ILoginUseCase, LoginUseCase>();
        services.AddScoped<IRefreshUseCase, RefreshUseCase>();
        services.AddScoped<ILogoutUseCase, LogoutUseCase>();
        services.AddScoped<IForgotPasswordUseCase, ForgotPasswordUseCase>();
        services.AddScoped<IResetPasswordUseCase, ResetPasswordUseCase>();
        services.AddScoped<IGetCurrentUserQuery, GetCurrentUserQuery>();

        // Account (ARCO: 1 query + 1 caso de uso por acción)
        services.AddScoped<IAccountExportQuery, AccountExportQuery>();
        services.AddScoped<IUpdateProfileUseCase, UpdateProfileUseCase>();
        services.AddScoped<IDeleteAccountUseCase, DeleteAccountUseCase>();

        // Products
        services.AddScoped<IProductQueries, ProductQueries>();
        services.AddScoped<ICreateProductUseCase, CreateProductUseCase>();
        services.AddScoped<IUpdateProductUseCase, UpdateProductUseCase>();
        services.AddScoped<IDeleteProductUseCase, DeleteProductUseCase>();
        services.AddScoped<IGetPresignedUploadUrlUseCase, GetPresignedUploadUrlUseCase>();
        services.AddScoped<IConfirmProductImageUseCase, ConfirmProductImageUseCase>();

        // Favorites
        services.AddScoped<IFavoriteQueries, FavoriteQueries>();
        services.AddScoped<IAddFavoriteUseCase, AddFavoriteUseCase>();
        services.AddScoped<IRemoveFavoriteUseCase, RemoveFavoriteUseCase>();

        // Cart
        services.AddScoped<ICartQueries, CartQueries>();
        services.AddScoped<IUpsertCartItemUseCase, UpsertCartItemUseCase>();
        services.AddScoped<IRemoveCartItemUseCase, RemoveCartItemUseCase>();

        // SellerAvailabilities
        services.AddScoped<ISellerAvailabilityQueries, SellerAvailabilityQueries>();
        services.AddScoped<IUpsertSellerAvailabilityUseCase, UpsertSellerAvailabilityUseCase>();

        // Orders
        services.AddScoped<IOrderQueries, OrderQueries>();
        services.AddScoped<ICreateOrderUseCase, CreateOrderUseCase>();

        // Appointments
        services.AddScoped<IConfirmAppointmentUseCase, ConfirmAppointmentUseCase>();
        services.AddScoped<ICompleteAppointmentOtpUseCase, CompleteAppointmentOtpUseCase>();
        services.AddScoped<IReportNoShowUseCase, ReportNoShowUseCase>();

        return services;
    }
}
