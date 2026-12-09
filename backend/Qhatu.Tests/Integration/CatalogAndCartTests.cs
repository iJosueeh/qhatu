using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Qhatu.Api.Common;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Features.Cart.Contracts;
using Qhatu.Api.Features.Products.Contracts;
using Qhatu.Api.Features.SellerAvailabilities.Contracts;
using Qhatu.Tests.Fixtures;

namespace Qhatu.Tests.Integration;

[Collection(PostgresRedisCollection.Name)]
public sealed class CatalogAndCartTests(QhatuTestFixture fixture)
{
    [Fact]
    public async Task Products_Crud_XminConcurrency_And_AntiIdor_ShouldWork()
    {
        var (sellerClient, _) = await TestAuthHelper.CreateVerifiedStudentClientAsync(fixture, "Vendedor Uno");
        var (otherClient, _) = await TestAuthHelper.CreateVerifiedStudentClientAsync(fixture, "Otro Estudiante");
        using var _1 = sellerClient;
        using var _2 = otherClient;

        // 1. Create product
        var createResp = await sellerClient.PostAsJsonAsync("/api/products", new
        {
            title = "Calculadora Científica Casio",
            description = "Calculadora en excelente estado para cursos de cálculo.",
            price = 45.50m,
            stock = 3,
            categoryId = TestAuthHelper.ElectronicsCategoryId,
            campusId = TestAuthHelper.LimaCentroCampusId,
            status = ProductStatus.Active
        });
        createResp.StatusCode.Should().Be(HttpStatusCode.Created, await createResp.Content.ReadAsStringAsync());
        var created = await createResp.Content.ReadFromJsonAsync<ProductDetailResponse>(TestAuthHelper.JsonOptions);
        created.Should().NotBeNull();
        created!.Price.Should().Be(45.50m);

        // 2. Public list & search
        using var anonClient = fixture.Factory.CreateClient();
        var listResp = await anonClient.GetFromJsonAsync<PagedResponse<ProductListItemResponse>>(
            $"/api/products?campusId={TestAuthHelper.LimaCentroCampusId}&search=Calculadora",
            TestAuthHelper.JsonOptions);
        listResp.Should().NotBeNull();
        listResp!.Items.Should().Contain(p => p.Id == created.Id);

        // 3. ST-01: Anti-IDOR (otro usuario intenta editar producto ajeno -> 403)
        var idorResp = await otherClient.PutAsJsonAsync($"/api/products/{created.Id}", new
        {
            title = "Hackeado",
            description = "Intento de modificación IDOR",
            price = 1.00m,
            stock = 1,
            categoryId = TestAuthHelper.ElectronicsCategoryId,
            campusId = TestAuthHelper.LimaCentroCampusId,
            status = ProductStatus.Active,
            version = created.Version
        });
        idorResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // 4. IT-05: Concurrencia optimista xmin
        var update1 = await sellerClient.PutAsJsonAsync($"/api/products/{created.Id}", new
        {
            title = "Calculadora Casio FX-991",
            description = "Actualizada con versión correcta.",
            price = 49.00m,
            stock = 2,
            categoryId = TestAuthHelper.ElectronicsCategoryId,
            campusId = TestAuthHelper.LimaCentroCampusId,
            status = ProductStatus.Active,
            version = created.Version
        });
        update1.StatusCode.Should().Be(HttpStatusCode.OK);

        // Segundo PUT con el xmin antiguo debe retornar 409 Conflict
        var updateStale = await sellerClient.PutAsJsonAsync($"/api/products/{created.Id}", new
        {
            title = "Calculadora Stale",
            description = "Intento con versión desactualizada.",
            price = 40.00m,
            stock = 1,
            categoryId = TestAuthHelper.ElectronicsCategoryId,
            campusId = TestAuthHelper.LimaCentroCampusId,
            status = ProductStatus.Active,
            version = created.Version
        });
        updateStale.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Favorites_And_Cart_ShouldWorkWithoutBlockingStock()
    {
        var (sellerClient, sellerSession) = await TestAuthHelper.CreateVerifiedStudentClientAsync(fixture, "Vendedor Dos");
        var (buyerClient, _) = await TestAuthHelper.CreateVerifiedStudentClientAsync(fixture, "Comprador Uno");
        using var _1 = sellerClient;
        using var _2 = buyerClient;

        var createResp = await sellerClient.PostAsJsonAsync("/api/products", new
        {
            title = "Protoboard 830 Puntos",
            description = "Protoboard nuevo sellado para laboratorio de circuitos.",
            price = 18.00m,
            stock = 5,
            categoryId = TestAuthHelper.ElectronicsCategoryId,
            campusId = TestAuthHelper.LimaCentroCampusId,
            status = ProductStatus.Active
        });
        var product = await createResp.Content.ReadFromJsonAsync<ProductDetailResponse>(TestAuthHelper.JsonOptions);

        // Favorites
        var addFav = await buyerClient.PutAsync($"/api/favorites/{product!.Id}", null);
        addFav.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var favList = await buyerClient.GetFromJsonAsync<PagedResponse<ProductListItemResponse>>(
            "/api/favorites", TestAuthHelper.JsonOptions);
        favList!.Items.Should().ContainSingle(p => p.Id == product.Id);

        // Cart
        var upsertCart = await buyerClient.PutAsJsonAsync($"/api/cart/items/{product.Id}", new { quantity = 2 });
        upsertCart.StatusCode.Should().Be(HttpStatusCode.OK);
        var cart = await upsertCart.Content.ReadFromJsonAsync<CartResponse>(TestAuthHelper.JsonOptions);
        cart!.TotalItems.Should().Be(2);
        cart.Groups.Should().ContainSingle(g => g.SellerId == sellerSession.User.UserId && g.Subtotal == 36.00m);

        // El stock en catálogo no debe haberse descontado
        var detail = await buyerClient.GetFromJsonAsync<ProductDetailResponse>(
            $"/api/products/{product.Id}", TestAuthHelper.JsonOptions);
        detail!.Stock.Should().Be(5);

        // Remove favorite & cart item
        (await buyerClient.DeleteAsync($"/api/favorites/{product.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await buyerClient.DeleteAsync($"/api/cart/items/{product.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task SellerAvailabilities_OverlappingSlot_ShouldReturn409Conflict()
    {
        var (sellerClient, sellerSession) = await TestAuthHelper.CreateVerifiedStudentClientAsync(fixture, "Vendedor Horarios");
        using var _ = sellerClient;

        var firstResp = await sellerClient.PutAsJsonAsync("/api/seller-availabilities", new
        {
            campusId = TestAuthHelper.LimaCentroCampusId,
            dayOfWeek = 1,
            startTime = "12:00:00",
            endTime = "13:00:00",
            isActive = true
        });
        firstResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Solapamiento 12:30 - 13:30 debe disparar EXCLUDE USING gist (23P01) -> 409 Conflict
        var overlapResp = await sellerClient.PutAsJsonAsync("/api/seller-availabilities", new
        {
            campusId = TestAuthHelper.LimaCentroCampusId,
            dayOfWeek = 1,
            startTime = "12:30:00",
            endTime = "13:30:00",
            isActive = true
        });
        overlapResp.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var list = await sellerClient.GetFromJsonAsync<List<SellerAvailabilityResponse>>(
            $"/api/sellers/{sellerSession.User.UserId}/availabilities", TestAuthHelper.JsonOptions);
        list.Should().ContainSingle();
    }
}
