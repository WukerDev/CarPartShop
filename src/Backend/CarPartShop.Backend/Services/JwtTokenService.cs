using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CarPartShop.Backend.Models;
using Microsoft.IdentityModel.Tokens;

namespace CarPartShop.Backend.Services;

public class JwtTokenService
{
    public const string LocalIssuer = "CarPartShop.LocalAuth";
    public const string LocalAudience = "carpartshop-frontend";
    private const string FallbackSecret = "CarPartShop_AutoPartsPro_JwtSigningSecretKey_2026_CourseEdition_256Bit!";

    private readonly SymmetricSecurityKey _signingKey;

    public JwtTokenService(IConfiguration configuration)
    {
        var secret = configuration["Authentication:JwtSecret"];
        if (string.IsNullOrWhiteSpace(secret) || secret.Length < 32)
        {
            secret = FallbackSecret;
        }

        _signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
    }

    public string GenerateToken(ShopUser user)
    {
        var roles = (user.Roles ?? "customer")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(ClaimTypes.Name, user.Username),
            new("preferred_username", user.Username),
            new(ClaimTypes.Email, user.Email),
            new("email", user.Email),
            new("name", string.IsNullOrWhiteSpace(user.FullName) ? user.Username : user.FullName)
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role.ToLowerInvariant()));
            claims.Add(new Claim("role", role.ToLowerInvariant()));
        }

        var credentials = new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: LocalIssuer,
            audience: LocalAudience,
            claims: claims,
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddHours(24),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public ClaimsPrincipal? ValidateLocalToken(string rawToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
            return null;

        var handler = new JwtSecurityTokenHandler();
        if (!handler.CanReadToken(rawToken))
            return null;

        try
        {
            var jwt = handler.ReadJwtToken(rawToken);
            if (!string.Equals(jwt.Issuer, LocalIssuer, StringComparison.Ordinal))
                return null;

            var validationParams = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = _signingKey,
                ValidateIssuer = true,
                ValidIssuer = LocalIssuer,
                ValidateAudience = true,
                ValidAudience = LocalAudience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.FromMinutes(2),
                NameClaimType = ClaimTypes.Name,
                RoleClaimType = ClaimTypes.Role
            };

            return handler.ValidateToken(rawToken, validationParams, out _);
        }
        catch
        {
            return null;
        }
    }
}
