using System.Security.Claims;
using System.Text.RegularExpressions;
using CarPartShop.Backend.Data;
using CarPartShop.Backend.Models;
using CarPartShop.Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarPartShop.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ShopDbContext _dbContext;
    private readonly JwtTokenService _jwtTokenService;
    private readonly PasswordHasher<ShopUser> _passwordHasher = new();

    public AuthController(ShopDbContext dbContext, JwtTokenService jwtTokenService)
    {
        _dbContext = dbContext;
        _jwtTokenService = jwtTokenService;
    }

    public record LoginDto(string Username, string Password);

    public record RegisterDto(
        string Username,
        string Email,
        string Password,
        string? FullName = null,
        string? Phone = null,
        string? ShippingAddress = null);

    public record UpdateProfileDto(
        string FullName,
        string Email,
        string? Phone = null,
        string? ShippingAddress = null,
        string? PreferredCourier = null,
        string? CompanyNip = null);

    public record ChangePasswordDto(string CurrentPassword, string NewPassword);

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.Password))
        {
            return BadRequest(new { message = "Nazwa użytkownika oraz hasło są wymagane." });
        }

        var identifier = dto.Username.Trim();
        var identifierLower = identifier.ToLowerInvariant();

        var user = await _dbContext.ShopUsers
            .FirstOrDefaultAsync(u => u.Username.ToLower() == identifierLower || u.Email.ToLower() == identifierLower);

        if (user == null)
        {
            return Unauthorized(new { message = "Nieprawidłowa nazwa użytkownika lub hasło." });
        }

        var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);
        if (verification == PasswordVerificationResult.Failed)
        {
            return Unauthorized(new { message = "Nieprawidłowa nazwa użytkownika lub hasło." });
        }

        var token = _jwtTokenService.GenerateToken(user);
        return Ok(new
        {
            token,
            user = MapUser(user)
        });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterDto dto)
    {
        var username = dto.Username?.Trim() ?? "";
        var email = dto.Email?.Trim().ToLowerInvariant() ?? "";

        if (username.Length < 3 || username.Length > 32 || !Regex.IsMatch(username, @"^[a-zA-Z0-9_.-]+$"))
        {
            return BadRequest(new { message = "Nazwa użytkownika musi mieć 3-32 znaki (litery, cyfry, kropka, myślnik, podkreślenie)." });
        }

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@') || !email.Contains('.'))
        {
            return BadRequest(new { message = "Podaj poprawny adres e-mail." });
        }

        if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 6)
        {
            return BadRequest(new { message = "Hasło musi mieć co najmniej 6 znaków." });
        }

        var usernameLower = username.ToLowerInvariant();
        var existsUsername = await _dbContext.ShopUsers.AnyAsync(u => u.Username.ToLower() == usernameLower);
        if (existsUsername)
        {
            return Conflict(new { message = "Wybrana nazwa użytkownika jest już zajęta." });
        }

        var existsEmail = await _dbContext.ShopUsers.AnyAsync(u => u.Email.ToLower() == email);
        if (existsEmail)
        {
            return Conflict(new { message = "Konto z tym adresem e-mail już istnieje." });
        }

        var newUser = new ShopUser
        {
            Username = username,
            Email = email,
            FullName = string.IsNullOrWhiteSpace(dto.FullName) ? username : dto.FullName.Trim(),
            Phone = dto.Phone?.Trim() ?? "",
            ShippingAddress = dto.ShippingAddress?.Trim() ?? "",
            PreferredCourier = "InPost Paczkomaty 24/7",
            Roles = "customer",
            CreatedAt = DateTime.UtcNow
        };
        newUser.PasswordHash = _passwordHasher.HashPassword(newUser, dto.Password);

        _dbContext.ShopUsers.Add(newUser);
        await _dbContext.SaveChangesAsync();

        var token = _jwtTokenService.GenerateToken(newUser);
        return StatusCode(201, new
        {
            token,
            user = MapUser(newUser)
        });
    }

    [Authorize]
    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile()
    {
        var user = await GetOrProvisionCurrentUserAsync();
        if (user == null)
        {
            return Unauthorized(new { message = "Brak autoryzacji." });
        }

        return Ok(MapUser(user));
    }

    [Authorize]
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDto dto)
    {
        var user = await GetOrProvisionCurrentUserAsync();
        if (user == null)
        {
            return Unauthorized(new { message = "Brak autoryzacji." });
        }

        if (string.IsNullOrWhiteSpace(dto.FullName))
        {
            return BadRequest(new { message = "Imię i nazwisko jest wymagane." });
        }

        var email = dto.Email?.Trim().ToLowerInvariant() ?? "";
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
        {
            return BadRequest(new { message = "Poprawny adres e-mail jest wymagany." });
        }

        var emailTaken = await _dbContext.ShopUsers
            .AnyAsync(u => u.Id != user.Id && u.Email.ToLower() == email);
        if (emailTaken)
        {
            return Conflict(new { message = "Ten adres e-mail jest już przypisany do innego konta." });
        }

        user.FullName = dto.FullName.Trim();
        user.Email = email;
        user.Phone = dto.Phone?.Trim() ?? "";
        user.ShippingAddress = dto.ShippingAddress?.Trim() ?? "";
        if (!string.IsNullOrWhiteSpace(dto.PreferredCourier))
        {
            user.PreferredCourier = dto.PreferredCourier.Trim();
        }
        user.CompanyNip = string.IsNullOrWhiteSpace(dto.CompanyNip) ? null : dto.CompanyNip.Trim();

        await _dbContext.SaveChangesAsync();

        return Ok(MapUser(user));
    }

    [Authorize]
    [HttpPut("password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDto dto)
    {
        var user = await GetOrProvisionCurrentUserAsync();
        if (user == null)
        {
            return Unauthorized(new { message = "Brak autoryzacji." });
        }

        if (string.IsNullOrWhiteSpace(dto.NewPassword) || dto.NewPassword.Length < 6)
        {
            return BadRequest(new { message = "Nowe hasło musi mieć co najmniej 6 znaków." });
        }

        if (!string.IsNullOrEmpty(user.PasswordHash))
        {
            var verify = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.CurrentPassword ?? "");
            if (verify == PasswordVerificationResult.Failed)
            {
                return BadRequest(new { message = "Aktualne hasło jest nieprawidłowe." });
            }
        }

        user.PasswordHash = _passwordHasher.HashPassword(user, dto.NewPassword);
        await _dbContext.SaveChangesAsync();

        return Ok(new { success = true, message = "Hasło zostało pomyślnie zmienione." });
    }

    private async Task<ShopUser?> GetOrProvisionCurrentUserAsync()
    {
        var username = User.Identity?.Name ?? User.FindFirst("preferred_username")?.Value;
        if (string.IsNullOrWhiteSpace(username))
        {
            return null;
        }

        var usernameLower = username.ToLowerInvariant();
        var user = await _dbContext.ShopUsers.FirstOrDefaultAsync(u => u.Username.ToLower() == usernameLower);
        if (user != null)
        {
            return user;
        }

        // Auto-provision local profile record for external Keycloak OIDC user
        var email = User.FindFirst(ClaimTypes.Email)?.Value
                    ?? User.FindFirst("email")?.Value
                    ?? $"{usernameLower}@autopartspro.pl";
        var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).Distinct().ToList();
        if (roles.Count == 0) roles.Add("customer");

        user = new ShopUser
        {
            Username = username,
            Email = email,
            FullName = User.FindFirst("name")?.Value ?? username,
            Roles = string.Join(",", roles),
            PreferredCourier = "InPost Paczkomaty 24/7",
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.ShopUsers.Add(user);
        await _dbContext.SaveChangesAsync();
        return user;
    }

    private static object MapUser(ShopUser user)
    {
        var roles = (user.Roles ?? "customer")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(r => r.ToLowerInvariant())
            .Distinct()
            .ToArray();

        return new
        {
            user.Id,
            user.Username,
            user.Email,
            user.FullName,
            user.Phone,
            user.ShippingAddress,
            user.PreferredCourier,
            CompanyNip = user.CompanyNip ?? "",
            Roles = roles,
            CreatedAt = user.CreatedAt.ToString("yyyy-MM-dd")
        };
    }
}
