using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using CarPartShop.Backend.Data;
using CarPartShop.Backend.Hubs;

namespace CarPartShop.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PaymentController : ControllerBase
{
    private readonly ShopDbContext _dbContext;
    private readonly IHubContext<ShopHub> _hubContext;
    private readonly ILogger<PaymentController> _logger;

    public PaymentController(
        ShopDbContext dbContext,
        IHubContext<ShopHub> hubContext,
        ILogger<PaymentController> logger)
    {
        _dbContext = dbContext;
        _hubContext = hubContext;
        _logger = logger;
    }

    public record ProcessPaymentDto(
        int OrderId,
        decimal Amount,
        string PaymentMethod,
        string? CardNumber = null,
        string? CardExpiry = null,
        string? CardCvv = null,
        string? BlikCode = null);

    [HttpPost("process")]
    public async Task<IActionResult> ProcessPayment([FromBody] ProcessPaymentDto dto)
    {
        if (dto == null || dto.OrderId <= 0)
            return BadRequest(new { message = "Identyfikator zamówienia jest wymagany." });

        if (dto.Amount <= 0)
            return BadRequest(new { message = "Kwota płatności musi być większa od zera." });

        var method = string.IsNullOrWhiteSpace(dto.PaymentMethod) ? "Card" : dto.PaymentMethod.Trim();

        if (method.Equals("Blik", StringComparison.OrdinalIgnoreCase))
        {
            var blik = dto.BlikCode?.Trim() ?? "";
            if (!Regex.IsMatch(blik, @"^\d{6}$"))
            {
                return BadRequest(new { message = "Kod BLIK musi składać się z dokładnie 6 cyfr." });
            }
            if (blik == "000000")
            {
                return BadRequest(new { message = "Transakcja BLIK została odrzucona przez bank (kod testowy odmowy)." });
            }
        }
        else if (method.Equals("Card", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(dto.CardNumber))
        {
            var digitsOnly = Regex.Replace(dto.CardNumber, @"[\s-]", "");
            if (!Regex.IsMatch(digitsOnly, @"^\d{13,19}$"))
            {
                return BadRequest(new { message = "Podaj prawidłowy numer karty płatniczej (13-19 cyfr)." });
            }
            if (!string.IsNullOrWhiteSpace(dto.CardExpiry) && !Regex.IsMatch(dto.CardExpiry.Trim(), @"^(0[1-9]|1[0-2])\/\d{2}$"))
            {
                return BadRequest(new { message = "Data ważności karty musi mieć format MM/RR (np. 12/28)." });
            }
            if (!string.IsNullOrWhiteSpace(dto.CardCvv) && !Regex.IsMatch(dto.CardCvv.Trim(), @"^\d{3,4}$"))
            {
                return BadRequest(new { message = "Kod CVV/CVC musi składać się z 3 lub 4 cyfr." });
            }
        }

        var order = await _dbContext.Orders.FirstOrDefaultAsync(o => o.Id == dto.OrderId);
        if (order == null)
            return NotFound(new { message = $"Zamówienie #{dto.OrderId} nie istnieje." });

        if (order.Status is "Cancelled" or "Returned")
            return BadRequest(new { message = "Nie można opłacić anulowanego lub zwróconego zamówienia." });

        if (order.TotalPrice > 0 && Math.Abs(order.TotalPrice - dto.Amount) > 0.05m)
        {
            return BadRequest(new { message = $"Kwota płatności ({dto.Amount:F2} PLN) nie zgadza się z wartością zamówienia ({order.TotalPrice:F2} PLN)." });
        }

        var transactionId = $"TX-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
        order.Status = "Paid";
        order.PaymentMethod = method;
        order.TransactionId = transactionId;
        if (string.IsNullOrWhiteSpace(order.TrackingNumber))
        {
            order.TrackingNumber = OrdersController.GenerateTrackingNumber(order.CourierName ?? "DPD");
        }
        order.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Zaksięgowano płatność {Amount} PLN dla zamówienia #{OrderId}, transakcja {TxId}",
            order.TotalPrice, order.Id, transactionId);

        var msg = $"Płatność {order.TotalPrice:F2} PLN zaksięgowana pomyślnie ({transactionId}).";
        if (_hubContext?.Clients != null)
        {
            var sent = false;
            if (!string.IsNullOrWhiteSpace(order.UserId) && order.UserId != "guest")
            {
                var uGroup = _hubContext.Clients.Group($"user_{order.UserId.ToLowerInvariant()}");
                if (uGroup != null)
                {
                    await uGroup.SendAsync("ReceiveOrderStatusChanged", order.Id, "Paid", msg);
                    sent = true;
                }
            }
            var aGroup = _hubContext.Clients.Group("admins");
            if (aGroup != null)
            {
                await aGroup.SendAsync("ReceiveOrderStatusChanged", order.Id, "Paid", msg);
                sent = true;
            }
            if (!sent && _hubContext.Clients.All != null)
            {
                await _hubContext.Clients.All.SendAsync("ReceiveOrderStatusChanged", order.Id, "Paid", msg);
            }
        }

        return Ok(new
        {
            Success = true,
            TransactionId = transactionId,
            TrackingNumber = order.TrackingNumber,
            Message = "Płatność powiodła się. Zamówienie przekazane do realizacji.",
            PaymentStatus = "PAID_SUCCESS",
            ProcessedAt = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss")
        });
    }
}
