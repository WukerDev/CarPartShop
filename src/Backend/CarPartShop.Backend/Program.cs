using System.Security.Claims;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using CarPartShop.Backend.Data;
using CarPartShop.Backend.Hubs;
using CarPartShop.Backend.Services;
using CarPartShop.Backend.Validators;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=App_Data/carpartshop.db";

var dbProvider = builder.Configuration.GetValue<string>("DatabaseProvider");
var useInMemory = builder.Configuration.GetValue<bool>("UseInMemoryDatabase");

if (string.IsNullOrWhiteSpace(dbProvider))
{
    if (useInMemory)
    {
        dbProvider = "InMemory";
    }
    else if (connectionString.Contains(".db", StringComparison.OrdinalIgnoreCase) ||
             connectionString.Contains(".sqlite", StringComparison.OrdinalIgnoreCase))
    {
        dbProvider = "Sqlite";
    }
    else if (connectionString.Contains("Initial Catalog=", StringComparison.OrdinalIgnoreCase) ||
             connectionString.Contains("Integrated Security=", StringComparison.OrdinalIgnoreCase) ||
             connectionString.Contains("TrustServerCertificate=", StringComparison.OrdinalIgnoreCase) ||
             connectionString.Contains("Server=tcp:", StringComparison.OrdinalIgnoreCase) ||
             connectionString.Contains(".database.windows.net", StringComparison.OrdinalIgnoreCase) ||
             connectionString.Contains("somee.com", StringComparison.OrdinalIgnoreCase))
    {
        dbProvider = "SqlServer";
    }
    else
    {
        dbProvider = "PostgreSql";
    }
}

builder.Services.AddDbContext<ShopDbContext>(options =>
{
    switch (dbProvider.ToLowerInvariant())
    {
        case "inmemory":
            options.UseInMemoryDatabase("CarPartShopDb");
            break;
        case "sqlite":
            var dsMatch = Regex.Match(connectionString, @"Data\s+Source\s*=\s*([^;]+)", RegexOptions.IgnoreCase);
            var resolvedConnString = connectionString;
            if (dsMatch.Success)
            {
                var rawDbPath = dsMatch.Groups[1].Value.Trim().Trim('"');
                if (!string.Equals(rawDbPath, ":memory:", StringComparison.OrdinalIgnoreCase))
                {
                    var fullDbPath = Path.IsPathRooted(rawDbPath)
                        ? rawDbPath
                        : Path.Combine(builder.Environment.ContentRootPath, rawDbPath);
                    var dbDir = Path.GetDirectoryName(fullDbPath);
                    if (!string.IsNullOrEmpty(dbDir) && !Directory.Exists(dbDir))
                    {
                        Directory.CreateDirectory(dbDir);
                    }
                    resolvedConnString = Regex.Replace(
                        connectionString,
                        @"Data\s+Source\s*=\s*([^;]+)",
                        $"Data Source={fullDbPath}",
                        RegexOptions.IgnoreCase);
                }
            }
            options.UseSqlite(resolvedConnString);
            break;
        case "sqlserver":
        case "mssql":
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null);
            });
            break;
        case "postgresql":
        case "npgsql":
        case "postgres":
        default:
            options.UseNpgsql(connectionString, npgsqlOptions =>
            {
                npgsqlOptions.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(5), errorCodesToAdd: null);
            });
            break;
    }
});

builder.Services.AddSingleton<JwtTokenService>();

var configuredAuthority = builder.Configuration["Authentication:Authority"];
var authority = configuredAuthority == null
    ? "http://keycloak:8080/identity/realms/carpartshop"
    : configuredAuthority.Trim();
var audience = builder.Configuration["Authentication:Audience"] ?? "account";
var requireHttpsMetadata = builder.Configuration.GetValue<bool>("Authentication:RequireHttpsMetadata", false);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    if (!string.IsNullOrWhiteSpace(authority))
    {
        options.Authority = authority;
        options.Audience = audience;
    }
    options.RequireHttpsMetadata = requireHttpsMetadata;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = false,
        ValidateAudience = false,
        ValidateLifetime = true,
        NameClaimType = "preferred_username",
        RoleClaimType = ClaimTypes.Role
    };

    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"].ToString();
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
            {
                context.Token = accessToken;
            }

            var authHeader = context.Request.Headers.Authorization.ToString();
            var rawToken = !string.IsNullOrEmpty(accessToken)
                ? accessToken
                : authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                    ? authHeader.Substring(7).Trim()
                    : null;

            if (!string.IsNullOrEmpty(rawToken))
            {
                var jwtService = context.HttpContext.RequestServices.GetRequiredService<JwtTokenService>();
                var localPrincipal = jwtService.ValidateLocalToken(rawToken);
                if (localPrincipal != null)
                {
                    context.Principal = localPrincipal;
                    context.Success();
                    return Task.CompletedTask;
                }

                // If Keycloak OIDC Authority is disabled (standalone/Somee mode), reject unknown tokens immediately
                if (string.IsNullOrWhiteSpace(authority))
                {
                    context.Fail("Nieprawidłowy lub wygasły token JWT.");
                }
            }

            return Task.CompletedTask;
        },
        OnTokenValidated = context =>
        {
            if (context.Principal?.Identity is ClaimsIdentity identity)
            {
                var preferredUsername = identity.FindFirst("preferred_username")?.Value;
                if (!string.IsNullOrWhiteSpace(preferredUsername) && !identity.HasClaim(c => c.Type == ClaimTypes.Name))
                {
                    identity.AddClaim(new Claim(ClaimTypes.Name, preferredUsername));
                }

                // Map Keycloak realm_access.roles -> ClaimTypes.Role
                var realmAccess = identity.FindFirst("realm_access")?.Value;
                if (!string.IsNullOrWhiteSpace(realmAccess))
                {
                    try
                    {
                        using var doc = JsonDocument.Parse(realmAccess);
                        if (doc.RootElement.TryGetProperty("roles", out var rolesArray) && rolesArray.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var r in rolesArray.EnumerateArray())
                            {
                                var roleName = r.GetString();
                                if (!string.IsNullOrWhiteSpace(roleName) &&
                                    !identity.HasClaim(ClaimTypes.Role, roleName.ToLowerInvariant()))
                                {
                                    identity.AddClaim(new Claim(ClaimTypes.Role, roleName.ToLowerInvariant()));
                                }
                            }
                        }
                    }
                    catch
                    {
                        // Ignore malformed realm_access claim
                    }
                }

                // Map flat "roles" claim if present from Keycloak protocol mapper
                foreach (var rc in identity.FindAll("roles").ToList())
                {
                    if (!string.IsNullOrWhiteSpace(rc.Value) && !identity.HasClaim(ClaimTypes.Role, rc.Value.ToLowerInvariant()))
                    {
                        identity.AddClaim(new Claim(ClaimTypes.Role, rc.Value.ToLowerInvariant()));
                    }
                }
            }

            return Task.CompletedTask;
        }
    };
});

builder.Services.AddAuthorization();

builder.Services.AddValidatorsFromAssemblyContaining<CreateOrderValidator>();

builder.Services.AddGrpc();
builder.Services.AddSignalR();
builder.Services.AddControllers();

builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy", policy =>
    {
        policy.SetIsOriginAllowed(_ => true)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials()
              .WithExposedHeaders("Grpc-Status", "Grpc-Message", "Grpc-Encoding", "Grpc-Accept-Encoding", "X-Grpc-Web");
    });
});

var app = builder.Build();

if (args.Contains("--seed") || args.Contains("--reseed"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
    try
    {
        await DbInitializer.ResetAndSeedAsync(db);
        Console.WriteLine("Database seeded successfully.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Database seed failed (check if database is reachable): {ex.Message}");
    }

    if (args.Contains("--exit"))
    {
        return;
    }
}
else
{
    using var scope = app.Services.CreateScope();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<ShopDbContext>();
        await DbInitializer.InitializeAsync(db);
        logger.LogInformation("Baza danych CarPartShop zainicjalizowana pomyślnie ({Provider}).", db.Database.ProviderName);
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Nie można połączyć się z bazą danych przy starcie. Może być wymagany ponowny rozruch lub baza jest w trakcie uruchamiania.");
    }
}

var wwwrootFolder = Path.Combine(app.Environment.ContentRootPath, "wwwroot");
var hasWwwroot = Directory.Exists(wwwrootFolder);
var hasIndexHtml = File.Exists(Path.Combine(wwwrootFolder, "index.html"));

if (hasWwwroot)
{
    app.UseStaticFiles();
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(wwwrootFolder),
        RequestPath = "/portal"
    });
}

app.UseRouting();
app.UseCors("CorsPolicy");

app.UseGrpcWeb(new GrpcWebOptions { DefaultEnabled = true });

app.UseAuthentication();
app.UseAuthorization();

app.MapGrpcService<CatalogGrpcService>().EnableGrpcWeb().RequireCors("CorsPolicy");
app.MapGrpcService<OrderGrpcService>().EnableGrpcWeb().RequireCors("CorsPolicy");
app.MapGrpcService<PaymentGrpcService>().EnableGrpcWeb().RequireCors("CorsPolicy");
app.MapGrpcService<NotificationGrpcService>().EnableGrpcWeb().RequireCors("CorsPolicy");

app.MapHub<ShopHub>("/hubs/shop").RequireCors("CorsPolicy");

app.MapControllers().RequireCors("CorsPolicy");

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", provider = dbProvider, timestamp = DateTime.UtcNow }));

if (hasIndexHtml)
{
    app.MapGet("/", () => Results.Redirect("/portal/"));
    app.MapFallbackToFile("/portal/{*path:nonfile}", "index.html");
    app.MapFallbackToFile("index.html");
}
else
{
    app.MapGet("/", () => "AutoParts Pro Backend API (.NET 10, gRPC, SignalR) działa poprawnie!");
}

app.Run();

public partial class Program { }
