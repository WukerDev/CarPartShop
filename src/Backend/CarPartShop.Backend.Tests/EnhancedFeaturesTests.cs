using System.Security.Claims;
using CarPartShop.Backend.Controllers;
using CarPartShop.Backend.Data;
using CarPartShop.Backend.Hubs;
using CarPartShop.Backend.Models;
using CarPartShop.Backend.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace CarPartShop.Backend.Tests;

public class EnhancedFeaturesTests
{
    private static ShopDbContext CreateInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<ShopDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new ShopDbContext(options);
    }

    private static JwtTokenService CreateJwtService()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Authentication:JwtSecret"] = "TestSecretKey_AutoPartsPro_UnitTests_MinimumLength_64Bytes_123456!"
            })
            .Build();
        return new JwtTokenService(config);
    }

    private static Mock<IHubContext<ShopHub>> CreateHubMock()
    {
        var hubMock = new Mock<IHubContext<ShopHub>>();
        var clientsMock = new Mock<IHubClients>();
        var clientProxyMock = new Mock<IClientProxy>();
        clientsMock.Setup(c => c.All).Returns(clientProxyMock.Object);
        clientsMock.Setup(c => c.Group(It.IsAny<string>())).Returns(clientProxyMock.Object);
        hubMock.Setup(h => h.Clients).Returns(clientsMock.Object);
        return hubMock;
    }

    private static void SetControllerUser(ControllerBase controller, string username, params string[] roles)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, username),
            new("preferred_username", username),
            new(ClaimTypes.Email, $"{username}@autopartspro.pl")
        };
        foreach (var r in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, r));
        }

        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"))
            }
        };
    }

    [Fact]
    public async Task Auth_RegisterAndLogin_IssuesValidSignedJwtAndRejectsUnsignedMockToken()
    {
        using var db = CreateInMemoryDbContext();
        var jwt = CreateJwtService();
        var controller = new AuthController(db, jwt);

        var regResult = await controller.Register(new AuthController.RegisterDto(
            "marek_auto", "marek@autopartspro.pl", "Haslo123!", "Marek Nowak")) as ObjectResult;

        regResult.Should().NotBeNull();
        regResult!.StatusCode.Should().Be(201);

        // Duplicate username returns 409 Conflict
        var dupResult = await controller.Register(new AuthController.RegisterDto(
            "marek_auto", "other@autopartspro.pl", "Haslo123!")) as ConflictObjectResult;
        dupResult.Should().NotBeNull();

        // Login returns valid signed JWT
        var loginResult = await controller.Login(new AuthController.LoginDto("marek_auto", "Haslo123!")) as OkObjectResult;
        loginResult.Should().NotBeNull();

        var json = System.Text.Json.JsonSerializer.Serialize(loginResult!.Value);
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var token = doc.RootElement.GetProperty("token").GetString();
        token.Should().NotBeNullOrWhiteSpace();

        var principal = jwt.ValidateLocalToken(token!);
        principal.Should().NotBeNull();
        principal!.Identity!.Name.Should().Be("marek_auto");
        principal.IsInRole("customer").Should().BeTrue();

        // Unsigned legacy mock token must be rejected
        jwt.ValidateLocalToken("mock.eyJwcmVmZXJyZWRfdXNlcm5hbWUiOiJhZG1pbiJ9.signature").Should().BeNull();
    }

    [Fact]
    public async Task CreateOrder_RejectsNegativeQuantityAndAppliesShippingAndTuning20Coupon()
    {
        using var db = CreateInMemoryDbContext();
        await DbInitializer.InitializeAsync(db);

        var part = await db.CarParts.FirstAsync(p => p.Price >= 100m && p.Price < 250m && p.StockQuantity >= 5);
        var hubMock = CreateHubMock();
        var controller = new OrdersController(db, hubMock.Object, NullLogger<OrdersController>.Instance);

        // Negative quantity must be rejected
        var badRes = await controller.CreateOrder(new OrdersController.CreateOrderDto(
            "Jan", "jan@test.pl", "500600700", "ul. Test 1", "Card", "DPD", null,
            new List<OrdersController.CreateOrderItemDto> { new(part.Id, -3) })) as BadRequestObjectResult;
        badRes.Should().NotBeNull();

        // Valid order under 300 PLN with TUNING20 coupon and DeferPayment = true
        var createRes = await controller.CreateOrder(new OrdersController.CreateOrderDto(
            "Jan Kowalski", "jan@test.pl", "500600700", "ul. Test 1", "Blik", "Kurier DPD 24h", "TUNING20",
            new List<OrdersController.CreateOrderItemDto> { new(part.Id, 1) },
            DeferPayment: true,
            BuyerNip: "PL5210000001")) as CreatedAtActionResult;

        createRes.Should().NotBeNull();
        var createdOrder = await db.Orders.OrderByDescending(o => o.Id).FirstAsync();
        createdOrder.Status.Should().Be("PendingPayment");
        createdOrder.ShippingCost.Should().Be(19.99m);
        createdOrder.DiscountCode.Should().Be("TUNING20");
        createdOrder.DiscountAmount.Should().Be(Math.Round(part.Price * 0.20m, 2));
        createdOrder.TotalPrice.Should().Be(part.Price - createdOrder.DiscountAmount + 19.99m);
        createdOrder.BuyerNip.Should().Be("PL5210000001");

        // PaymentController rejects test decline BLIK 000000
        var paymentController = new PaymentController(db, hubMock.Object, NullLogger<PaymentController>.Instance);
        var declined = await paymentController.ProcessPayment(new PaymentController.ProcessPaymentDto(
            createdOrder.Id, createdOrder.TotalPrice, "Blik", BlikCode: "000000")) as BadRequestObjectResult;
        declined.Should().NotBeNull();

        // PaymentController accepts valid 6-digit BLIK and transitions order to Paid
        var paid = await paymentController.ProcessPayment(new PaymentController.ProcessPaymentDto(
            createdOrder.Id, createdOrder.TotalPrice, "Blik", BlikCode: "777888")) as OkObjectResult;
        paid.Should().NotBeNull();

        var updatedOrder = await db.Orders.FindAsync(createdOrder.Id);
        updatedOrder!.Status.Should().Be("Paid");
        updatedOrder.TransactionId.Should().StartWith("TX-");
        updatedOrder.TrackingNumber.Should().StartWith("DPD");
    }

    [Fact]
    public async Task ReturnsRma_TwoStepCustomerRequestAndAdminApprovalRestoresStock()
    {
        using var db = CreateInMemoryDbContext();
        var part = new CarPart { Name = "Tarcza", PartNumber = "T-1", Price = 200m, StockQuantity = 5 };
        db.CarParts.Add(part);
        await db.SaveChangesAsync();

        var order = new Order
        {
            UserId = "klient",
            CustomerName = "Jan",
            Email = "klient@autopartspro.pl",
            Status = "Delivered",
            TotalPrice = 219.99m,
            ShippingCost = 19.99m,
            Items = new List<OrderItem>
            {
                new() { CarPartId = part.Id, PartName = part.Name, PartNumber = part.PartNumber, Quantity = 2, UnitPrice = 200m, TotalPrice = 400m }
            }
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        var hubMock = CreateHubMock();
        var controller = new OrdersController(db, hubMock.Object, NullLogger<OrdersController>.Instance);
        SetControllerUser(controller, "klient", "customer");

        // Step 1: Customer requests return -> Pending, stock NOT restored yet
        var reqRes = await controller.RequestReturn(new OrdersController.ReturnRequestDto(order.Id, "Nie pasuje", "Nowe")) as OkObjectResult;
        reqRes.Should().NotBeNull();

        (await db.Orders.FindAsync(order.Id))!.ReturnStatus.Should().Be("Pending");
        (await db.CarParts.FindAsync(part.Id))!.StockQuantity.Should().Be(5);

        // Step 2: Admin approves return -> Approved, Returned, stock restored (+2 = 7)
        SetControllerUser(controller, "admin", "admin", "customer");
        var approveRes = await controller.ResolveReturn(order.Id, new OrdersController.ResolveReturnDto(true, "Przyjęto")) as OkObjectResult;
        approveRes.Should().NotBeNull();

        var finalOrder = await db.Orders.FindAsync(order.Id);
        finalOrder!.Status.Should().Be("Returned");
        finalOrder.ReturnStatus.Should().Be("Approved");
        (await db.CarParts.FindAsync(part.Id))!.StockQuantity.Should().Be(7);
    }

    [Fact]
    public async Task VehicleController_DecodeVin_RecognizesVolkswagenGolfAndRejectsInvalidVin()
    {
        using var db = CreateInMemoryDbContext();
        db.Vehicles.Add(new VehicleModel { Make = "Volkswagen", Model = "Golf VII", YearFrom = 2012, YearTo = 2020 });
        await db.SaveChangesAsync();

        var controller = new VehicleController(db);

        var badVin = await controller.DecodeVin("SHORT123") as BadRequestObjectResult;
        badVin.Should().NotBeNull();

        var okRes = await controller.DecodeVin("WVWZZZAUZJW123456") as OkObjectResult;
        okRes.Should().NotBeNull();

        var json = System.Text.Json.JsonSerializer.Serialize(okRes!.Value);
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        doc.RootElement.GetProperty("make").GetString().Should().Be("Volkswagen");
        doc.RootElement.GetProperty("model").GetString().Should().Be("Golf VII");
        doc.RootElement.GetProperty("year").GetInt32().Should().Be(2018);
    }

    [Fact]
    public async Task CatalogController_PolishDiacriticsSearchAndCarYearFilter_WorksCorrectly()
    {
        using var db = CreateInMemoryDbContext();
        db.Vehicles.Add(new VehicleModel { Make = "Volkswagen", Model = "Golf VII", YearFrom = 2012, YearTo = 2020 });
        db.CarParts.AddRange(
            new CarPart { Name = "Łożysko koła przedniego SKF", PartNumber = "SKF-1", Price = 180m, StockQuantity = 5, Compatibility = "VW Golf VII" },
            new CarPart { Name = "Płyn uniwersalny", PartNumber = "UNI-1", Price = 40m, StockQuantity = 10, Compatibility = "Uniwersalny" }
        );
        await db.SaveChangesAsync();

        var controller = new CatalogController(db);

        // Polish diacritics case-insensitive search ("łożysko" matches "Łożysko")
        var polishSearch = await controller.GetParts(null, "łożysko", null, null, null, null, null, null) as OkObjectResult;
        using (var doc = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(polishSearch!.Value)))
        {
            doc.RootElement.GetProperty("TotalCount").GetInt32().Should().Be(1);
        }

        // Year inside 2012..2020 returns both VW Golf VII + Universal
        var yearMatch = await controller.GetParts(null, null, null, null, null, "Volkswagen", "Golf VII", 2016) as OkObjectResult;
        using (var doc = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(yearMatch!.Value)))
        {
            doc.RootElement.GetProperty("TotalCount").GetInt32().Should().Be(2);
        }

        // Year outside 2012..2020 (e.g. 1998) returns only Universal
        var yearMismatch = await controller.GetParts(null, null, null, null, null, "Volkswagen", "Golf VII", 1998) as OkObjectResult;
        using (var doc = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(yearMismatch!.Value)))
        {
            doc.RootElement.GetProperty("TotalCount").GetInt32().Should().Be(1);
        }
    }

    [Fact]
    public async Task AdminController_DashboardAndCouponsCrud_WorkCorrectly()
    {
        using var db = CreateInMemoryDbContext();
        await DbInitializer.InitializeAsync(db);

        var controller = new AdminController(db);
        SetControllerUser(controller, "admin", "admin", "customer");

        var dashRes = await controller.GetDashboard() as OkObjectResult;
        dashRes.Should().NotBeNull();

        var createCoupon = await controller.CreateCoupon(new AdminController.CreateCouponDto(
            "TEST30", "Testowy rabat 30%", DiscountPercent: 30m)) as ObjectResult;
        createCoupon.Should().NotBeNull();
        createCoupon!.StatusCode.Should().Be(201);

        var created = await db.Coupons.FirstAsync(c => c.Code == "TEST30");
        created.IsActive.Should().BeTrue();

        await controller.ToggleCoupon(created.Id);
        (await db.Coupons.FindAsync(created.Id))!.IsActive.Should().BeFalse();

        await controller.DeleteCoupon(created.Id);
        (await db.Coupons.FindAsync(created.Id)).Should().BeNull();
    }
}
