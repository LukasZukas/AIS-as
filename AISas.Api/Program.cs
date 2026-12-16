using System.IdentityModel.Tokens.Jwt;
using System.Threading.RateLimiting;
using AisAs.Api.Data;
using AISas.Api.Auth;
using AISas.Api.Controllers;
using AISas.Api.OpenApi;
using AISas.Api.tables;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

var cs = builder.Configuration.GetConnectionString("Default");
builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseMySql(cs, ServerVersion.AutoDetect(cs)));

// --- Authentication: JWT bearer tokens -------------------------------------------------------
builder.Services.AddOptions<JwtOptions>()
    .Bind(builder.Configuration.GetSection(JwtOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart(); // refuse to start without a signing key of at least 32 characters

builder.Services.AddOptions<TwoFactorOptions>()
    .Bind(builder.Configuration.GetSection(TwoFactorOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<TwoFactorService>();
builder.Services.AddScoped<AccessService>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>(); // PBKDF2, salted

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((o, jwtOptions) =>
    {
        var jwt = jwtOptions.Value;
        o.MapInboundClaims = false; // keep claim names as in the token: sub, role, sid
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = TokenService.CreateSigningKey(jwt),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256], // reject "alg": "none" and others
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = JwtRegisteredClaimNames.Sub,
            RoleClaimType = AuthClaims.Role
        };
        o.Events = new JwtBearerEvents
        {
            // A valid signature is not enough: the login session must not be logged out.
            OnTokenValidated = async context =>
            {
                var sessionId = context.Principal?.GetSessionId();
                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var now = DateTime.UtcNow;
                var active = sessionId is not null && await db.RefreshTokens.AnyAsync(t =>
                    t.SessionId == sessionId && t.RevokedAt == null && t.ExpiresAt > now);
                if (!active) context.Fail("The session has been logged out.");
            }
        };
    });
builder.Services.AddAuthorization();

// Login, 2FA, register and refresh are limited per IP address, so passwords and 6-digit
// codes cannot be guessed by brute force. Too many requests get 429.
var authPermitsPerMinute = builder.Configuration.GetValue("RateLimiting:AuthPermitsPerMinute", 20);
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(AuthController.RateLimitPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = authPermitsPerMinute, Window = TimeSpan.FromMinutes(1) }));
});

// The web frontend runs on another origin (Vite dev server, static hosting), so the browser
// needs CORS permission. Only the origins listed in Cors:AllowedOrigins are allowed.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p
    .WithOrigins(allowedOrigins)
    .AllowAnyHeader()
    .AllowAnyMethod()
    .WithExposedHeaders("Location", "Retry-After")));

// On a hosting provider the API runs behind a proxy that terminates HTTPS. Trust its
// X-Forwarded-For/Proto headers so the rate limiter sees the real client IP.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});

// Errors (including empty 401/403/404 responses) are returned as JSON problem details.
builder.Services.AddProblemDetails();
builder.Services.AddControllers();
builder.Services.AddAisasOpenApi(); // summaries, examples, Bearer scheme: OpenApi/OpenApiDocumentation.cs

var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();

// The OpenAPI document is public: /openapi/v1.json, /openapi/v1.yaml and a readable page at /docs.
app.MapOpenApi();
app.MapOpenApi("/openapi/{documentName}.yaml");
app.MapScalarApiReference("/docs", o => o
    .WithTitle("AISas API")
    .AddPreferredSecuritySchemes("Bearer")
    .HideDeveloperTools()
    .DisableAgent());
await StartupTasks.RunAsync(app);

if (!app.Configuration.GetValue<bool>("DisableHttpsRedirection"))
    app.UseHttpsRedirection();

app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
   .AllowAnonymous()
   .WithTags("Health")
   .WithSummary("Health check used by the hosting provider");

app.Run();
