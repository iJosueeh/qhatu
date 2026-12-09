using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Qhatu.Api.Domain.Enums;
using Qhatu.Api.Features.Appointments.Contracts;
using Qhatu.Api.Features.Orders.Contracts;
using Qhatu.Api.Features.Products.Contracts;
using Qhatu.Tests.Fixtures;

namespace Qhatu.Tests.Integration;

[Collection(PostgresRedisCollection.Name)]
public sealed class OrdersAndAppointmentsTests(QhatuTestFixture fixture)
{
    private static readonly Guid LimaCentroMeetingPointId = Guid.Parse("01930000-0000-7000-8200-000000000001");

    private static DateTimeOffset NextMondayLima(int hour, int minute)
    {
        var limaTz = TimeZoneInfo.FindSystemTimeZoneById("America/Lima");
        var nowLima = TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, limaTz);
        var daysUntilMonday = ((int)DayOfWeek.Monday - (int)nowLima.DayOfWeek + 7) % 7;
        if (daysUntilMonday == 0)
        {
            daysUntilMonday = 7;
        }

        var targetDate = nowLima.Date.AddDays(daysUntilMonday).AddHours(hour).AddMinutes(minute);
        return new DateTimeOffset(targetDate, limaTz.GetUtcOffset(targetDate));
    }

    private static async Task SetupSellerAvailabilityAsync(HttpClient sellerClient, int dayOfWeek, string start, string end)
    {
        var resp = await sellerClient.PutAsJsonAsync("/api/seller-availabilities", new
        {
            campusId = TestAuthHelper.LimaCentroCampusId,
            dayOfWeek,
            startTime = start,
            endTime = end,
            isActive = true
        });
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static async Task<ProductDetailResponse> CreateProductAsync(HttpClient sellerClient, string title, int stock, decimal price = 25.00m)
    {
        var resp = await sellerClient.PostAsJsonAsync("/api/products", new
        {
            title,
            description = "Producto de prueba para flujo de pedidos y citas.",
            price,
            stock,
            categoryId = TestAuthHelper.ElectronicsCategoryId,
            campusId = TestAuthHelper.LimaCentroCampusId,
            status = ProductStatus.Active
        });
        resp.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await resp.Content.ReadFromJsonAsync<ProductDetailResponse>(TestAuthHelper.JsonOptions))!;
    }

    [Fact]
    public async Task IT02_ConcurrentOrdersForLastUnit_ShouldAllowOnlyOneAndReturn409ForSecond()
    {
        var (sellerClient, sellerSession) = await TestAuthHelper.CreateVerifiedStudentClientAsync(fixture, "Seller IT02");
        var (buyer1Client, _) = await TestAuthHelper.CreateVerifiedStudentClientAsync(fixture, "Buyer1 IT02");
        var (buyer2Client, _) = await TestAuthHelper.CreateVerifiedStudentClientAsync(fixture, "Buyer2 IT02");
        using var _1 = sellerClient;
        using var _2 = buyer1Client;
        using var _3 = buyer2Client;

        await SetupSellerAvailabilityAsync(sellerClient, 1, "10:00:00", "18:00:00");
        var product = await CreateProductAsync(sellerClient, "Libro Único", stock: 1);

        (await buyer1Client.PutAsJsonAsync($"/api/cart/items/{product.Id}", new { quantity = 1 })).StatusCode.Should().Be(HttpStatusCode.OK);
        (await buyer2Client.PutAsJsonAsync($"/api/cart/items/{product.Id}", new { quantity = 1 })).StatusCode.Should().Be(HttpStatusCode.OK);

        var start1 = NextMondayLima(11, 0);
        var start2 = NextMondayLima(12, 0);

        var task1 = buyer1Client.PostAsJsonAsync("/api/orders", new
        {
            sellerId = sellerSession.User.UserId,
            campusId = TestAuthHelper.LimaCentroCampusId,
            meetingPointId = LimaCentroMeetingPointId,
            startsAt = start1,
            endsAt = start1.AddMinutes(30),
            paymentMethod = PaymentMethod.Yape
        });
        var task2 = buyer2Client.PostAsJsonAsync("/api/orders", new
        {
            sellerId = sellerSession.User.UserId,
            campusId = TestAuthHelper.LimaCentroCampusId,
            meetingPointId = LimaCentroMeetingPointId,
            startsAt = start2,
            endsAt = start2.AddMinutes(30),
            paymentMethod = PaymentMethod.Plin
        });

        var responses = await Task.WhenAll(task1, task2);
        var statuses = responses.Select(r => r.StatusCode).OrderBy(s => (int)s).ToList();
        statuses.Should().Equal(HttpStatusCode.Created, HttpStatusCode.Conflict);

        var detail = await sellerClient.GetFromJsonAsync<ProductDetailResponse>($"/api/products/{product.Id}", TestAuthHelper.JsonOptions);
        detail!.Stock.Should().Be(0);
        detail.Status.Should().Be(ProductStatus.OutOfStock);
    }

    [Fact]
    public async Task IT03_ConcurrentMultiItemOrders_ShouldNotDeadlock()
    {
        var (sellerClient, sellerSession) = await TestAuthHelper.CreateVerifiedStudentClientAsync(fixture, "Seller IT03");
        var (buyer1Client, _) = await TestAuthHelper.CreateVerifiedStudentClientAsync(fixture, "Buyer1 IT03");
        var (buyer2Client, _) = await TestAuthHelper.CreateVerifiedStudentClientAsync(fixture, "Buyer2 IT03");
        using var _1 = sellerClient;
        using var _2 = buyer1Client;
        using var _3 = buyer2Client;

        await SetupSellerAvailabilityAsync(sellerClient, 1, "10:00:00", "18:00:00");
        var prodA = await CreateProductAsync(sellerClient, "Item A", stock: 2);
        var prodB = await CreateProductAsync(sellerClient, "Item B", stock: 2);

        // Buyer1 agrega A luego B; Buyer2 agrega B luego A
        await buyer1Client.PutAsJsonAsync($"/api/cart/items/{prodA.Id}", new { quantity = 1 });
        await buyer1Client.PutAsJsonAsync($"/api/cart/items/{prodB.Id}", new { quantity = 1 });
        await buyer2Client.PutAsJsonAsync($"/api/cart/items/{prodB.Id}", new { quantity = 1 });
        await buyer2Client.PutAsJsonAsync($"/api/cart/items/{prodA.Id}", new { quantity = 1 });

        var start1 = NextMondayLima(13, 0);
        var start2 = NextMondayLima(14, 0);

        var t1 = buyer1Client.PostAsJsonAsync("/api/orders", new
        {
            sellerId = sellerSession.User.UserId,
            campusId = TestAuthHelper.LimaCentroCampusId,
            meetingPointId = LimaCentroMeetingPointId,
            startsAt = start1,
            endsAt = start1.AddMinutes(30),
            paymentMethod = PaymentMethod.Cash
        });
        var t2 = buyer2Client.PostAsJsonAsync("/api/orders", new
        {
            sellerId = sellerSession.User.UserId,
            campusId = TestAuthHelper.LimaCentroCampusId,
            meetingPointId = LimaCentroMeetingPointId,
            startsAt = start2,
            endsAt = start2.AddMinutes(30),
            paymentMethod = PaymentMethod.Yape
        });

        var responses = await Task.WhenAll(t1, t2);
        responses.Should().OnlyContain(r => r.StatusCode == HttpStatusCode.Created);
    }

    [Fact]
    public async Task IT04_And_OtpFlow_ShouldDetectAppointmentOverlapAndCompleteDelivery()
    {
        var (sellerClient, sellerSession) = await TestAuthHelper.CreateVerifiedStudentClientAsync(fixture, "Seller IT04");
        var (buyer1Client, _) = await TestAuthHelper.CreateVerifiedStudentClientAsync(fixture, "Buyer1 IT04");
        var (buyer2Client, _) = await TestAuthHelper.CreateVerifiedStudentClientAsync(fixture, "Buyer2 IT04");
        var (outsiderClient, _) = await TestAuthHelper.CreateVerifiedStudentClientAsync(fixture, "Outsider");
        using var _1 = sellerClient;
        using var _2 = buyer1Client;
        using var _3 = buyer2Client;
        using var _4 = outsiderClient;

        await SetupSellerAvailabilityAsync(sellerClient, 1, "10:00:00", "18:00:00");
        var prod1 = await CreateProductAsync(sellerClient, "Multímetro", stock: 2);

        await buyer1Client.PutAsJsonAsync($"/api/cart/items/{prod1.Id}", new { quantity = 1 });
        await buyer2Client.PutAsJsonAsync($"/api/cart/items/{prod1.Id}", new { quantity = 1 });

        var slot1Start = NextMondayLima(12, 0);
        var slot2Start = NextMondayLima(12, 15);

        var order1Resp = await buyer1Client.PostAsJsonAsync("/api/orders", new
        {
            sellerId = sellerSession.User.UserId,
            campusId = TestAuthHelper.LimaCentroCampusId,
            meetingPointId = LimaCentroMeetingPointId,
            startsAt = slot1Start,
            endsAt = slot1Start.AddMinutes(30),
            paymentMethod = PaymentMethod.Yape
        });
        order1Resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var order1 = (await order1Resp.Content.ReadFromJsonAsync<OrderDetailResponse>(TestAuthHelper.JsonOptions))!;
        order1.Appointment.OtpCode.Should().NotBeNullOrWhiteSpace();

        // ST-01: Vendedor NO ve el OTP en GET /api/orders/{id}; tercero recibe 403
        var sellerView = await sellerClient.GetFromJsonAsync<OrderDetailResponse>($"/api/orders/{order1.Id}", TestAuthHelper.JsonOptions);
        sellerView!.Appointment.OtpCode.Should().BeNull();
        (await outsiderClient.GetAsync($"/api/orders/{order1.Id}")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var order2Resp = await buyer2Client.PostAsJsonAsync("/api/orders", new
        {
            sellerId = sellerSession.User.UserId,
            campusId = TestAuthHelper.LimaCentroCampusId,
            meetingPointId = LimaCentroMeetingPointId,
            startsAt = slot2Start,
            endsAt = slot2Start.AddMinutes(30),
            paymentMethod = PaymentMethod.Cash
        });
        order2Resp.StatusCode.Should().Be(HttpStatusCode.Created);
        var order2 = (await order2Resp.Content.ReadFromJsonAsync<OrderDetailResponse>(TestAuthHelper.JsonOptions))!;

        // Confirmar cita 1 -> OK
        var confirm1 = await sellerClient.PostAsJsonAsync($"/api/appointments/{order1.Appointment.AppointmentId}/confirm", new
        {
            version = order1.Appointment.Version
        });
        confirm1.StatusCode.Should().Be(HttpStatusCode.OK);
        var confirmedAppt1 = (await confirm1.Content.ReadFromJsonAsync<AppointmentResponse>(TestAuthHelper.JsonOptions))!;

        // IT-04: Confirmar cita 2 solapada (12:15-12:45 vs 12:00-12:30) -> 409 Conflict (23P01)
        var confirm2 = await sellerClient.PostAsJsonAsync($"/api/appointments/{order2.Appointment.AppointmentId}/confirm", new
        {
            version = order2.Appointment.Version
        });
        confirm2.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Completar cita 1 con OTP
        var completeResp = await sellerClient.PostAsJsonAsync($"/api/appointments/{confirmedAppt1.Id}/complete", new
        {
            otpQrCode = order1.Appointment.OtpCode,
            version = confirmedAppt1.Version
        });
        completeResp.StatusCode.Should().Be(HttpStatusCode.OK);

        var finalOrder1 = await buyer1Client.GetFromJsonAsync<OrderDetailResponse>($"/api/orders/{order1.Id}", TestAuthHelper.JsonOptions);
        finalOrder1!.Status.Should().Be(OrderStatus.Delivered);
    }

    [Fact]
    public async Task IT07_TwoNoShows_ShouldRestoreStockAndSuspendBuyer()
    {
        var (sellerClient, sellerSession) = await TestAuthHelper.CreateVerifiedStudentClientAsync(fixture, "Seller IT07");
        var (buyerClient, _) = await TestAuthHelper.CreateVerifiedStudentClientAsync(fixture, "Buyer IT07");
        using var _1 = sellerClient;
        using var _2 = buyerClient;

        // Habilitar disponibilidad todos los días de la semana para poder agendar cita ya vencida
        var pastEnd = DateTimeOffset.UtcNow.AddMinutes(-10);
        var pastStart = pastEnd.AddMinutes(-30);
        var limaTz = TimeZoneInfo.FindSystemTimeZoneById("America/Lima");
        var pastLimaStart = TimeZoneInfo.ConvertTime(pastStart, limaTz);
        var isoDay = pastLimaStart.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)pastLimaStart.DayOfWeek;

        await SetupSellerAvailabilityAsync(sellerClient, isoDay, "00:00:00", "23:59:00");
        var product = await CreateProductAsync(sellerClient, "Arduino Uno", stock: 2);

        // Crear y reportar NoShow 1 y 2
        for (var i = 0; i < 2; i++)
        {
            var cartResp = await buyerClient.PutAsJsonAsync($"/api/cart/items/{product.Id}", new { quantity = 1 });
            cartResp.StatusCode.Should().Be(HttpStatusCode.OK, await cartResp.Content.ReadAsStringAsync());
            var orderResp = await buyerClient.PostAsJsonAsync("/api/orders", new
            {
                sellerId = sellerSession.User.UserId,
                campusId = TestAuthHelper.LimaCentroCampusId,
                meetingPointId = LimaCentroMeetingPointId,
                startsAt = pastStart,
                endsAt = pastEnd,
                paymentMethod = PaymentMethod.Cash
            });
            orderResp.StatusCode.Should().Be(HttpStatusCode.Created, await orderResp.Content.ReadAsStringAsync());
            var order = (await orderResp.Content.ReadFromJsonAsync<OrderDetailResponse>(TestAuthHelper.JsonOptions))!;

            var noShowResp = await sellerClient.PostAsJsonAsync($"/api/appointments/{order.Appointment.AppointmentId}/no-show", new
            {
                reason = $"Inasistencia {i + 1}",
                version = order.Appointment.Version
            });
            noShowResp.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        // Stock restaurado a 2
        var prodAfter = await sellerClient.GetFromJsonAsync<ProductDetailResponse>($"/api/products/{product.Id}", TestAuthHelper.JsonOptions);
        prodAfter!.Stock.Should().Be(2);

        // Tercer pedido debe ser rechazado con 403 Forbidden (BUYER_SUSPENDED)
        await buyerClient.PutAsJsonAsync($"/api/cart/items/{product.Id}", new { quantity = 1 });
        var blockedResp = await buyerClient.PostAsJsonAsync("/api/orders", new
        {
            sellerId = sellerSession.User.UserId,
            campusId = TestAuthHelper.LimaCentroCampusId,
            meetingPointId = LimaCentroMeetingPointId,
            startsAt = pastStart,
            endsAt = pastEnd,
            paymentMethod = PaymentMethod.Cash
        });
        blockedResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
