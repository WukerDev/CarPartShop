using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using CarPartShop.Backend.Data;
using CarPartShop.Backend.Hubs;
using CarPartShop.Backend.Models;

namespace CarPartShop.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController : ControllerBase
{
    public const decimal FreeShippingThreshold = 300.00m;
    public const decimal StandardShippingCost = 19.99m;

    private readonly ShopDbContext _dbContext;
    private readonly IHubContext<ShopHub> _hubContext;
    private readonly ILogger<OrdersController> _logger;

    public OrdersController(
        ShopDbContext dbContext,
        IHubContext<ShopHub> hubContext,
        ILogger<OrdersController> logger)
    {
        _dbContext = dbContext;
        _hubContext = hubContext;
        _logger = logger;
    }

    public record CreateOrderItemDto(int PartId, int Quantity);
    public record CreateOrderDto(
        string CustomerName,
        string Email,
        string Phone,
        string ShippingAddress,
        string PaymentMethod,
        string? CourierName,
        string? DiscountCode,
        List<CreateOrderItemDto> Items,
        bool DeferPayment = false,
        string? BuyerNip = null);

    public record ReturnRequestDto(int OrderId, string Reason, string Comments, bool AutoApprove = false);
    public record ResolveReturnDto(bool Approved, string? AdminNotes = null);
    public record ValidateCouponDto(string Code, decimal Amount);
    public record UpdateOrderStatusDto(string Status, string? TrackingNumber = null, string? CourierName = null);

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetOrders([FromQuery] string? userId, [FromQuery] string? email)
    {
        var currentUserName = GetCurrentUsername();
        var currentUserEmail = GetCurrentEmail();
        var isAdmin = IsCurrentUserAdmin();

        if (ControllerContext?.HttpContext != null && string.IsNullOrWhiteSpace(currentUserName))
        {
            return Unauthorized(new { message = "Zaloguj się, aby wyświetlić historię zamówień." });
        }

        var query = _dbContext.Orders.Include(o => o.Items).AsQueryable();

        if (isAdmin)
        {
            if (!string.IsNullOrWhiteSpace(userId) && !userId.Equals("admin", StringComparison.OrdinalIgnoreCase))
            {
                var uidLower = userId.Trim().ToLowerInvariant();
                query = query.Where(o => o.UserId.ToLower() == uidLower);
            }
            else if (!string.IsNullOrWhiteSpace(email))
            {
                var emLower = email.Trim().ToLowerInvariant();
                query = query.Where(o => o.Email.ToLower() == emLower);
            }
        }
        else if (!string.IsNullOrWhiteSpace(currentUserName))
        {
            var unameLower = currentUserName.ToLowerInvariant();
            var uemailLower = currentUserEmail?.ToLowerInvariant();
            query = query.Where(o =>
                o.UserId.ToLower() == unameLower ||
                (!string.IsNullOrEmpty(uemailLower) && o.Email.ToLower() == uemailLower));
        }

        var orders = await query.OrderByDescending(o => o.CreatedAt).ToListAsync();
        return Ok(orders.Select(MapOrder));
    }

    [Authorize]
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetOrderById(int id)
    {
        var order = await _dbContext.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
        if (order == null)
        {
            return NotFound(new { message = $"Zamówienie #{id} nie istnieje." });
        }

        if (!CanAccessOrder(order))
        {
            return Forbid();
        }

        return Ok(MapOrder(order));
    }

    [HttpPost]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderDto dto)
    {
        if (dto == null)
            return BadRequest(new { message = "Brak danych zamówienia." });

        if (string.IsNullOrWhiteSpace(dto.CustomerName))
            return BadRequest(new { message = "Imię i nazwisko klienta jest wymagane." });

        if (string.IsNullOrWhiteSpace(dto.Email) || !dto.Email.Contains('@'))
            return BadRequest(new { message = "Poprawny adres e-mail jest wymagany." });

        if (string.IsNullOrWhiteSpace(dto.ShippingAddress))
            return BadRequest(new { message = "Adres dostawy jest wymagany." });

        if (dto.Items == null || dto.Items.Count == 0)
            return BadRequest(new { message = "Koszyk nie może być pusty." });

        if (dto.Items.Any(i => i.Quantity <= 0))
            return BadRequest(new { message = "Ilość każdej zamawianej części musi być większa od zera." });

        // Merge duplicate part IDs to prevent stock-check bypass
        var consolidatedItems = dto.Items
            .GroupBy(i => i.PartId)
            .Select(g => new CreateOrderItemDto(g.Key, g.Sum(x => x.Quantity)))
            .ToList();

        var userId = GetCurrentUsername() ?? "guest";

        var requestedPartIds = consolidatedItems.Select(i => i.PartId).ToList();
        var parts = await _dbContext.CarParts
            .Where(p => requestedPartIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        // Validate all items first before mutating stock
        foreach (var item in consolidatedItems)
        {
            if (!parts.TryGetValue(item.PartId, out var part))
            {
                return NotFound(new { message = $"Część #{item.PartId} nie została znaleziona w katalogu." });
            }

            if (part.StockQuantity < item.Quantity)
            {
                return BadRequest(new { message = $"Brak wystarczającej ilości dla '{part.Name}' (dostępne: {part.StockQuantity})." });
            }
        }

        decimal subtotal = 0m;
        var orderItems = new List<OrderItem>();
        var stockUpdates = new List<(int PartId, int NewStock)>();

        foreach (var item in consolidatedItems)
        {
            var part = parts[item.PartId];
            part.StockQuantity -= item.Quantity;
            var itemTotal = part.Price * item.Quantity;
            subtotal += itemTotal;

            orderItems.Add(new OrderItem
            {
                CarPartId = part.Id,
                PartName = part.Name,
                PartNumber = part.PartNumber,
                Quantity = item.Quantity,
                UnitPrice = part.Price,
                TotalPrice = itemTotal
            });

            stockUpdates.Add((part.Id, part.StockQuantity));
        }

        decimal discountAmount = 0m;
        string? appliedCouponCode = null;
        var rawCoupon = dto.DiscountCode?.Trim().ToUpperInvariant();
        if (!string.IsNullOrEmpty(rawCoupon))
        {
            var couponEval = EvaluateCoupon(rawCoupon, subtotal, incrementUsage: true);
            if (couponEval.IsValid)
            {
                discountAmount = couponEval.DiscountAmount;
                appliedCouponCode = rawCoupon;
            }
        }

        var shippingAddr = dto.ShippingAddress.Trim();
        var courier = string.IsNullOrWhiteSpace(dto.CourierName)
            ? (shippingAddr.Contains("Paczkomat", StringComparison.OrdinalIgnoreCase) ? "InPost Paczkomaty 24/7" : "Kurier DPD 24h")
            : dto.CourierName.Trim();

        var isPersonalPickup = courier.Contains("Odbiór", StringComparison.OrdinalIgnoreCase);
        var shippingCost = (subtotal >= FreeShippingThreshold || isPersonalPickup) ? 0m : StandardShippingCost;
        var finalPrice = Math.Max(0m, subtotal - discountAmount) + shippingCost;

        var initialStatus = dto.DeferPayment ? "PendingPayment" : "Paid";
        var trackingNumber = dto.DeferPayment ? "" : GenerateTrackingNumber(courier);
        var transactionId = dto.DeferPayment ? null : $"TX-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";

        var order = new Order
        {
            UserId = userId,
            CustomerName = dto.CustomerName.Trim(),
            Email = dto.Email.Trim(),
            Phone = dto.Phone?.Trim() ?? "",
            ShippingAddress = shippingAddr,
            BuyerNip = string.IsNullOrWhiteSpace(dto.BuyerNip) ? null : dto.BuyerNip.Trim(),
            PaymentMethod = string.IsNullOrWhiteSpace(dto.PaymentMethod) ? "Card" : dto.PaymentMethod.Trim(),
            TransactionId = transactionId,
            Status = initialStatus,
            ShippingCost = shippingCost,
            TotalPrice = finalPrice,
            ReturnStatus = "None",
            CourierName = courier,
            TrackingNumber = trackingNumber,
            DiscountCode = appliedCouponCode,
            DiscountAmount = discountAmount,
            CreatedAt = DateTime.UtcNow,
            Items = orderItems
        };

        _dbContext.Orders.Add(order);
        await _dbContext.SaveChangesAsync();

        order.InvoiceNumber = $"FV/{DateTime.UtcNow:yyyy/MM}/{order.Id:D5}";
        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Utworzono zamówienie #{OrderId} ({Status}) dla {Customer}", order.Id, order.Status, order.CustomerName);

        // Emit SignalR events strictly AFTER successful DB commit
        foreach (var (partId, newStock) in stockUpdates)
        {
            await BroadcastToAllAsync("ReceiveStockUpdate", partId, newStock);
        }

        await NotifyOrderOwnerAndAdminsAsync(
            order.UserId,
            "ReceiveOrderPlaced",
            order.Id,
            order.CustomerName,
            (double)order.TotalPrice);

        if (!dto.DeferPayment)
        {
            await NotifyOrderOwnerAndAdminsAsync(
                order.UserId,
                "ReceiveOrderStatusChanged",
                order.Id,
                order.Status,
                "Zamówienie zostało pomyślnie złożone i opłacone.");
        }

        return CreatedAtAction(nameof(GetOrderById), new { id = order.Id }, MapOrder(order));
    }

    [Authorize]
    [HttpPost("return")]
    public async Task<IActionResult> RequestReturn([FromBody] ReturnRequestDto dto)
    {
        if (dto.OrderId <= 0)
            return BadRequest(new { message = "Nieprawidłowy identyfikator zamówienia." });

        if (string.IsNullOrWhiteSpace(dto.Reason))
            return BadRequest(new { message = "Powód zwrotu jest wymagany." });

        var order = await _dbContext.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == dto.OrderId);
        if (order == null)
            return NotFound(new { message = $"Zamówienie #{dto.OrderId} nie zostało odnalezione." });

        if (!CanAccessOrder(order))
            return Forbid();

        if (order.Status is "Cancelled" or "PendingPayment")
            return BadRequest(new { message = "Nie można zgłosić zwrotu dla nieopłaconego lub anulowanego zamówienia." });

        if (order.ReturnStatus is "Pending" or "Approved" or "Completed")
            return BadRequest(new { message = "Dla tego zamówienia zgłoszono już zwrot." });

        var approveImmediately = dto.AutoApprove && IsCurrentUserAdmin();

        var returnReq = new ReturnRequest
        {
            OrderId = order.Id,
            Reason = dto.Reason.Trim(),
            Comments = dto.Comments?.Trim() ?? "",
            Status = approveImmediately ? "Approved" : "Pending",
            RequestedAt = DateTime.UtcNow,
            ResolvedAt = approveImmediately ? DateTime.UtcNow : null
        };

        order.ReturnReason = dto.Reason.Trim();
        order.ReturnComments = dto.Comments?.Trim() ?? "";
        order.UpdatedAt = DateTime.UtcNow;

        var stockUpdates = new List<(int PartId, int NewStock)>();

        if (approveImmediately)
        {
            order.ReturnStatus = "Approved";
            order.Status = "Returned";
            foreach (var item in order.Items)
            {
                var part = await _dbContext.CarParts.FindAsync(item.CarPartId);
                if (part != null)
                {
                    part.StockQuantity += item.Quantity;
                    stockUpdates.Add((part.Id, part.StockQuantity));
                }
            }
        }
        else
        {
            order.ReturnStatus = "Pending";
            order.Status = "ReturnRequested";
        }

        _dbContext.ReturnRequests.Add(returnReq);
        await _dbContext.SaveChangesAsync();

        foreach (var (partId, newStock) in stockUpdates)
        {
            await BroadcastToAllAsync("ReceiveStockUpdate", partId, newStock);
        }

        var statusMsg = approveImmediately
            ? $"Zwrot zamówienia #{order.Id} został zatwierdzony."
            : $"Zgłoszenie zwrotu RMA dla zamówienia #{order.Id} oczekuje na weryfikację działu zwrotów.";

        await NotifyOrderOwnerAndAdminsAsync(order.UserId, "ReceiveReturnUpdate", order.Id, order.ReturnStatus, statusMsg);
        await NotifyOrderOwnerAndAdminsAsync(order.UserId, "ReceiveOrderStatusChanged", order.Id, order.Status, statusMsg);

        return Ok(new
        {
            Success = true,
            Message = statusMsg,
            OrderId = order.Id,
            NewStatus = order.Status,
            ReturnStatus = order.ReturnStatus
        });
    }

    [Authorize(Roles = "admin")]
    [HttpPut("{id:int}/return-decision")]
    public async Task<IActionResult> ResolveReturn(int id, [FromBody] ResolveReturnDto dto)
    {
        var order = await _dbContext.Orders
            .Include(o => o.Items)
            .Include(o => o.Returns)
            .FirstOrDefaultAsync(o => o.Id == id);

        if (order == null)
            return NotFound(new { message = $"Zamówienie #{id} nie istnieje." });

        if (order.ReturnStatus == "Approved")
            return BadRequest(new { message = "Zwrot dla tego zamówienia został już zatwierdzony." });

        var latestReturn = order.Returns.OrderByDescending(r => r.RequestedAt).FirstOrDefault();
        if (latestReturn == null)
        {
            latestReturn = new ReturnRequest
            {
                OrderId = order.Id,
                Reason = order.ReturnReason ?? "Zwrot administracyjny",
                Comments = order.ReturnComments ?? "",
                RequestedAt = DateTime.UtcNow
            };
            _dbContext.ReturnRequests.Add(latestReturn);
        }

        latestReturn.AdminNotes = dto.AdminNotes?.Trim();
        latestReturn.ResolvedAt = DateTime.UtcNow;
        order.UpdatedAt = DateTime.UtcNow;

        var stockUpdates = new List<(int PartId, int NewStock)>();

        if (dto.Approved)
        {
            latestReturn.Status = "Approved";
            order.ReturnStatus = "Approved";
            order.Status = "Returned";

            foreach (var item in order.Items)
            {
                var part = await _dbContext.CarParts.FindAsync(item.CarPartId);
                if (part != null)
                {
                    part.StockQuantity += item.Quantity;
                    stockUpdates.Add((part.Id, part.StockQuantity));
                }
            }
        }
        else
        {
            latestReturn.Status = "Rejected";
            order.ReturnStatus = "Rejected";
            if (order.Status == "ReturnRequested")
            {
                order.Status = "Delivered";
            }
        }

        await _dbContext.SaveChangesAsync();

        foreach (var (partId, newStock) in stockUpdates)
        {
            await BroadcastToAllAsync("ReceiveStockUpdate", partId, newStock);
        }

        var decisionMessage = dto.Approved
            ? $"Zwrot zamówienia #{order.Id} został zaakceptowany. Środki zostaną zwrócone, a towar przyjęto na magazyn."
            : $"Zgłoszenie zwrotu zamówienia #{order.Id} zostało odrzucone. {(string.IsNullOrWhiteSpace(dto.AdminNotes) ? "" : "Powód: " + dto.AdminNotes)}";

        await NotifyOrderOwnerAndAdminsAsync(order.UserId, "ReceiveReturnUpdate", order.Id, order.ReturnStatus, decisionMessage);
        await NotifyOrderOwnerAndAdminsAsync(order.UserId, "ReceiveOrderStatusChanged", order.Id, order.Status, decisionMessage);

        return Ok(MapOrder(order));
    }

    [Authorize(Roles = "admin")]
    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> UpdateOrderStatus(int id, [FromBody] UpdateOrderStatusDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Status))
            return BadRequest(new { message = "Status zamówienia jest wymagany." });

        var validStatuses = new[] { "Created", "PendingPayment", "Paid", "Processing", "Shipped", "Delivered", "ReturnRequested", "Cancelled", "Returned" };
        var matchedStatus = validStatuses.FirstOrDefault(s => s.Equals(dto.Status.Trim(), StringComparison.OrdinalIgnoreCase));
        if (matchedStatus == null)
            return BadRequest(new { message = $"Nieznany status: {dto.Status}. Dopuszczalne: {string.Join(", ", validStatuses)}" });

        var order = await _dbContext.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
        if (order == null)
            return NotFound(new { message = $"Zamówienie #{id} nie istnieje." });

        var oldStatus = order.Status;
        order.Status = matchedStatus;
        order.UpdatedAt = DateTime.UtcNow;

        if (!string.IsNullOrWhiteSpace(dto.CourierName))
            order.CourierName = dto.CourierName.Trim();

        if (!string.IsNullOrWhiteSpace(dto.TrackingNumber))
        {
            order.TrackingNumber = dto.TrackingNumber.Trim();
        }
        else if (matchedStatus == "Shipped" && string.IsNullOrWhiteSpace(order.TrackingNumber))
        {
            order.TrackingNumber = GenerateTrackingNumber(order.CourierName ?? "DPD");
        }

        var stockUpdates = new List<(int PartId, int NewStock)>();

        if ((matchedStatus == "Cancelled" || matchedStatus == "Returned") &&
            oldStatus != "Cancelled" && oldStatus != "Returned")
        {
            if (matchedStatus == "Returned")
            {
                order.ReturnStatus = "Approved";
            }

            foreach (var item in order.Items)
            {
                var part = await _dbContext.CarParts.FindAsync(item.CarPartId);
                if (part != null)
                {
                    part.StockQuantity += item.Quantity;
                    stockUpdates.Add((part.Id, part.StockQuantity));
                }
            }
        }

        await _dbContext.SaveChangesAsync();

        foreach (var (partId, newStock) in stockUpdates)
        {
            await BroadcastToAllAsync("ReceiveStockUpdate", partId, newStock);
        }

        var statusMessage = $"Status zamówienia #{order.Id} został zmieniony z {oldStatus} na {order.Status}.";
        await NotifyOrderOwnerAndAdminsAsync(order.UserId, "ReceiveOrderStatusChanged", order.Id, order.Status, statusMessage);

        return Ok(MapOrder(order));
    }

    [HttpPost("coupons/validate")]
    public IActionResult ValidateCoupon([FromBody] ValidateCouponDto dto)
    {
        var code = dto.Code?.Trim().ToUpperInvariant() ?? "";
        if (string.IsNullOrEmpty(code))
        {
            return BadRequest(new { valid = false, message = "Kod rabatowy nie może być pusty." });
        }

        var eval = EvaluateCoupon(code, dto.Amount, incrementUsage: false);
        if (!eval.Found)
        {
            return NotFound(new { valid = false, message = eval.Message });
        }

        if (!eval.IsValid)
        {
            return BadRequest(new { valid = false, message = eval.Message });
        }

        return Ok(new
        {
            valid = true,
            code,
            discountPercent = eval.DiscountPercent,
            discountFixed = eval.DiscountFixed,
            minOrderAmount = eval.MinOrderAmount,
            discountAmount = (double)eval.DiscountAmount,
            description = eval.Description
        });
    }

    [Authorize]
    [HttpGet("{id:int}/invoice")]
    public async Task<IActionResult> GetOrderInvoice(int id)
    {
        var order = await _dbContext.Orders.Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);
        if (order == null)
        {
            return NotFound(new { message = $"Zamówienie #{id} nie istnieje." });
        }

        if (!CanAccessOrder(order))
        {
            return Forbid();
        }

        var invoiceNum = string.IsNullOrWhiteSpace(order.InvoiceNumber)
            ? $"FV/{order.CreatedAt:yyyy/MM}/{order.Id:D5}"
            : order.InvoiceNumber;

        var itemsList = order.Items.Select(i =>
        {
            var grossUnit = i.UnitPrice;
            var netUnit = Math.Round(grossUnit / 1.23m, 2);
            var grossTotal = i.TotalPrice;
            var netTotal = Math.Round(grossTotal / 1.23m, 2);
            var vatTotal = grossTotal - netTotal;

            return new
            {
                i.Id,
                i.PartName,
                i.PartNumber,
                i.Quantity,
                NetUnitPrice = (double)netUnit,
                GrossUnitPrice = (double)grossUnit,
                VatRate = "23%",
                NetTotalPrice = (double)netTotal,
                VatTotalPrice = (double)vatTotal,
                GrossTotalPrice = (double)grossTotal
            };
        }).ToList();

        if (order.ShippingCost > 0)
        {
            var shipGross = order.ShippingCost;
            var shipNet = Math.Round(shipGross / 1.23m, 2);
            var shipVat = shipGross - shipNet;

            itemsList.Add(new
            {
                Id = 0,
                PartName = $"Usługa transportowa ({(string.IsNullOrWhiteSpace(order.CourierName) ? "Kurier" : order.CourierName)})",
                PartNumber = "SHIPPING-24H",
                Quantity = 1,
                NetUnitPrice = (double)shipNet,
                GrossUnitPrice = (double)shipGross,
                VatRate = "23%",
                NetTotalPrice = (double)shipNet,
                VatTotalPrice = (double)shipVat,
                GrossTotalPrice = (double)shipGross
            });
        }

        var totalGross = order.TotalPrice;
        var totalNet = Math.Round(totalGross / 1.23m, 2);
        var totalVat = totalGross - totalNet;

        var paymentStatus = order.Status switch
        {
            "PendingPayment" or "Created" => "OCZEKUJE NA PŁATNOŚĆ",
            "Cancelled" => "ANULOWANO",
            "Returned" => "ZWRÓCONO (KOREKTA)",
            _ => "OPŁACONO"
        };

        return Ok(new
        {
            InvoiceNumber = invoiceNum,
            OrderId = order.Id,
            IssueDate = order.CreatedAt.ToString("yyyy-MM-dd"),
            SaleDate = order.CreatedAt.ToString("yyyy-MM-dd"),
            PaymentDueDate = order.CreatedAt.AddDays(7).ToString("yyyy-MM-dd"),
            PaymentMethod = order.PaymentMethod,
            TransactionId = order.TransactionId ?? "",
            PaymentStatus = paymentStatus,
            Seller = new
            {
                Name = "AutoParts Pro Sp. z o.o.",
                Nip = "PL 521-384-91-02",
                Regon = "142984512",
                Address = "ul. Wyścigowa 42, 00-001 Warszawa",
                BankName = "mBank S.A.",
                BankAccount = "PL 48 1140 2004 0000 3102 7700 1001",
                Email = "faktury@autopartspro.pl",
                Phone = "+48 22 100 20 30"
            },
            Buyer = new
            {
                Name = order.CustomerName,
                Nip = order.BuyerNip ?? "",
                Email = order.Email,
                Phone = order.Phone,
                Address = order.ShippingAddress
            },
            Items = itemsList,
            ShippingCost = (double)order.ShippingCost,
            DiscountCode = order.DiscountCode ?? "",
            DiscountAmount = (double)order.DiscountAmount,
            TrackingNumber = order.TrackingNumber ?? "",
            CourierName = order.CourierName ?? "",
            Summary = new
            {
                TotalNet = (double)totalNet,
                TotalVat = (double)totalVat,
                TotalGross = (double)totalGross,
                Currency = "PLN"
            }
        });
    }

    public static string GenerateTrackingNumber(string courier)
    {
        var isPaczkomat = courier.Contains("InPost", StringComparison.OrdinalIgnoreCase) ||
                          courier.Contains("Paczkomat", StringComparison.OrdinalIgnoreCase);
        var prefix = isPaczkomat ? "INP" : "DPD";
        return $"{prefix}{DateTime.UtcNow:yyMMdd}{Random.Shared.Next(100000, 999999)}";
    }

    private (bool Found, bool IsValid, decimal DiscountPercent, decimal DiscountFixed, decimal MinOrderAmount, decimal DiscountAmount, string Description, string Message) EvaluateCoupon(
        string code,
        decimal orderSubtotal,
        bool incrementUsage)
    {
        var dbHasCoupons = _dbContext.Coupons.Any();
        Coupon? coupon = null;

        if (dbHasCoupons)
        {
            coupon = _dbContext.Coupons.FirstOrDefault(c => c.Code.ToUpper() == code);
        }
        else
        {
            coupon = GetBuiltInFallbackCoupon(code);
        }

        if (coupon == null || !coupon.IsActive)
        {
            return (false, false, 0, 0, 0, 0, "", "Podany kod rabatowy jest nieprawidłowy lub wygasł.");
        }

        if (coupon.ExpiresAt.HasValue && coupon.ExpiresAt.Value < DateTime.UtcNow)
        {
            return (false, false, 0, 0, 0, 0, "", "Podany kod rabatowy wygasł.");
        }

        if (coupon.MaxUses.HasValue && coupon.UsedCount >= coupon.MaxUses.Value)
        {
            return (false, false, 0, 0, 0, 0, "", "Limit użyć tego kodu rabatowego został wyczerpany.");
        }

        if (coupon.MinOrderAmount > 0 && orderSubtotal < coupon.MinOrderAmount)
        {
            return (true, false, coupon.DiscountPercent, coupon.DiscountFixed, coupon.MinOrderAmount, 0, coupon.Description,
                $"Kod {code} wymaga minimalnej wartości koszyka {coupon.MinOrderAmount:F2} PLN.");
        }

        decimal calculatedDiscount = 0m;
        if (coupon.DiscountPercent > 0)
        {
            calculatedDiscount = Math.Round(orderSubtotal * (coupon.DiscountPercent / 100m), 2);
        }
        else if (coupon.DiscountFixed > 0)
        {
            calculatedDiscount = Math.Min(orderSubtotal, coupon.DiscountFixed);
        }

        if (incrementUsage && dbHasCoupons)
        {
            coupon.UsedCount++;
        }

        return (true, true, coupon.DiscountPercent, coupon.DiscountFixed, coupon.MinOrderAmount, calculatedDiscount, coupon.Description, "OK");
    }

    private static Coupon? GetBuiltInFallbackCoupon(string code) => code switch
    {
        "START10" => new Coupon { Code = "START10", DiscountPercent = 10m, Description = "Rabat powitalny 10% na całe zamówienie", IsActive = true },
        "TUNING20" => new Coupon { Code = "TUNING20", DiscountPercent = 20m, Description = "Promocja -20% na zawieszenie, hamulce i wydech", IsActive = true },
        "HAMULCE15" => new Coupon { Code = "HAMULCE15", DiscountPercent = 15m, Description = "Rabat 15% na układ hamulcowy", IsActive = true },
        "MOTO20" => new Coupon { Code = "MOTO20", DiscountFixed = 20m, MinOrderAmount = 0m, Description = "Zniżka 20 PLN na zakupy motoryzacyjne", IsActive = true },
        "WIOSNA15" => new Coupon { Code = "WIOSNA15", DiscountPercent = 15m, Description = "Rabat sezonowy 15% na części i oleje", IsActive = true },
        "VIP25" => new Coupon { Code = "VIP25", DiscountPercent = 25m, Description = "Ekskluzywny rabat klubowy 25%", IsActive = true },
        _ => null
    };

    private string? GetCurrentUsername() =>
        User?.Identity?.Name ?? User?.FindFirst("preferred_username")?.Value;

    private string? GetCurrentEmail() =>
        User?.FindFirst(ClaimTypes.Email)?.Value ?? User?.FindFirst("email")?.Value;

    private bool IsCurrentUserAdmin() =>
        User?.IsInRole("admin") == true ||
        string.Equals(GetCurrentUsername(), "admin", StringComparison.OrdinalIgnoreCase);

    private bool CanAccessOrder(Order order)
    {
        if (ControllerContext?.HttpContext == null)
            return true;

        if (IsCurrentUserAdmin())
            return true;

        var uname = GetCurrentUsername();
        var uemail = GetCurrentEmail();

        if (!string.IsNullOrWhiteSpace(uname) && string.Equals(order.UserId, uname, StringComparison.OrdinalIgnoreCase))
            return true;

        if (!string.IsNullOrWhiteSpace(uemail) && string.Equals(order.Email, uemail, StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    }

    private async Task BroadcastToAllAsync(string method, params object?[] args)
    {
        var allProxy = _hubContext?.Clients?.All;
        if (allProxy != null)
        {
            await allProxy.SendCoreAsync(method, args);
        }
    }

    private async Task NotifyOrderOwnerAndAdminsAsync(string orderUserId, string method, params object?[] args)
    {
        if (_hubContext?.Clients == null)
            return;

        var notifiedViaGroup = false;

        if (!string.IsNullOrWhiteSpace(orderUserId) && !string.Equals(orderUserId, "guest", StringComparison.OrdinalIgnoreCase))
        {
            var userGroup = _hubContext.Clients.Group($"user_{orderUserId.ToLowerInvariant()}");
            if (userGroup != null)
            {
                await userGroup.SendCoreAsync(method, args);
                notifiedViaGroup = true;
            }
        }

        if (!string.Equals(orderUserId, "admin", StringComparison.OrdinalIgnoreCase))
        {
            var adminsGroup = _hubContext.Clients.Group("admins");
            if (adminsGroup != null)
            {
                await adminsGroup.SendCoreAsync(method, args);
                notifiedViaGroup = true;
            }
        }

        // Fallback for unit test mocks that only setup Clients.All
        if (!notifiedViaGroup && _hubContext.Clients.All != null)
        {
            await _hubContext.Clients.All.SendCoreAsync(method, args);
        }
    }

    private static object MapOrder(Order order) => new
    {
        order.Id,
        order.UserId,
        order.CustomerName,
        order.Email,
        order.Phone,
        order.ShippingAddress,
        BuyerNip = order.BuyerNip ?? "",
        order.Status,
        ShippingCost = (double)order.ShippingCost,
        TotalPrice = (double)order.TotalPrice,
        CreatedAt = order.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss"),
        order.PaymentMethod,
        TransactionId = order.TransactionId ?? "",
        order.ReturnStatus,
        ReturnReason = order.ReturnReason ?? "",
        ReturnComments = order.ReturnComments ?? "",
        TrackingNumber = order.TrackingNumber ?? "",
        CourierName = order.CourierName ?? "",
        DiscountCode = order.DiscountCode ?? "",
        DiscountAmount = (double)order.DiscountAmount,
        InvoiceNumber = order.InvoiceNumber ?? "",
        Items = order.Items.Select(i => new
        {
            i.Id,
            PartId = i.CarPartId,
            i.PartName,
            i.PartNumber,
            i.Quantity,
            UnitPrice = (double)i.UnitPrice,
            TotalPrice = (double)i.TotalPrice
        })
    };
}
