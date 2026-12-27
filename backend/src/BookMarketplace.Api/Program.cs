using System.Text;
using BookMarketplace.Api.Auth;
using BookMarketplace.Api.Middleware;
using BookMarketplace.Domain.Enums;
using BookMarketplace.Infrastructure;
using BookMarketplace.Infrastructure.Auth;
using BookMarketplace.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var connectionString =
    builder.Configuration.GetConnectionString("Default");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Connection string 'ConnectionStrings:Default' is missing. " +
        "Use 'dotnet user-secrets' in development or the " +
        "ConnectionStrings__Default environment variable in production.");
}

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var problemDetails = new ValidationProblemDetails(
                context.ModelState)
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "One or more validation errors occurred.",
                Detail = "Please correct the validation errors and try again."
            };

            problemDetails.Extensions["traceId"] =
                context.HttpContext.TraceIdentifier;

            return new BadRequestObjectResult(problemDetails);
        };
    });

builder.Services.AddProblemDetails();

builder.Services.AddDbContext<MarketplaceDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services.AddAuthInfrastructure();
builder.Services.AddCatalogInfrastructure();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

// Reuse the validated JwtOptions so the signing key is configured in one place.
builder.Services
    .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, jwtOptions) =>
    {
        var jwt = jwtOptions.Value;

        // Keep claim names as issued ("sub", "role") instead of
        // remapping them to long Microsoft URIs.
        bearer.MapInboundClaims = false;

        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwt.SecretKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "sub",
            RoleClaimType = "role"
        };

        // Read the access token from the HttpOnly cookie.
        // The Authorization header still works (curl, tests, mobile apps).
        bearer.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                if (string.IsNullOrEmpty(context.Token) &&
                    context.Request.Cookies.TryGetValue(
                        AuthCookies.AccessToken,
                        out var cookieToken))
                {
                    context.Token = cookieToken;
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(
        Policies.AdminOnly,
        policy => policy.RequireRole(nameof(UserRole.Admin)))
    .AddPolicy(
        Policies.SellerOrAdmin,
        policy => policy.RequireRole(
            nameof(UserRole.Seller),
            nameof(UserRole.Admin)));

builder.Services.AddHealthChecks()
    .AddDbContextCheck<MarketplaceDbContext>();

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

// Order matters: authenticate first, then authorize.
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "BookMarketplace.Api"
}));

app.MapHealthChecks("/health/database");

app.MapControllers();

app.Run();

public partial class Program
{
}