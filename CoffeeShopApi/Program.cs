using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using CoffeeShopApi.Data;
using CoffeeShopApi.Middlewares;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using Serilog.Formatting.Compact;

var builder = WebApplication.CreateBuilder(args);

// Логи пишемо в JSON (структуровано): у файл завжди, у консоль поза Development.
// У Development консоль лишається текстовою, щоб її було зручно читати.
builder.Host.UseSerilog((context, config) =>
{
    config
        .ReadFrom.Configuration(context.Configuration)
        .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("App", "CoffeeShopApi")
        .WriteTo.File(new CompactJsonFormatter(), "logs/coffeeshop-.json",
            rollingInterval: RollingInterval.Day, retainedFileCountLimit: 7);
    if (context.HostingEnvironment.IsDevelopment())
        config.WriteTo.Console();
    else
        config.WriteTo.Console(new CompactJsonFormatter());
});

builder.Services.AddControllers();
// /health повертає Healthy, тільки якщо є з'єднання з базою
builder.Services.AddHealthChecks().AddDbContextCheck<CoffeeShopContext>();

// Захист від підбору пароля: 5 спроб за хвилину з однієї адреси
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
});

builder.Services.AddDbContext<CoffeeShopContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("CoffeeShop")));

// Якщо ключ не заданий, генеруємо випадковий: після перезапуску треба увійти знову
var jwtKey = builder.Configuration["Jwt:Key"];
var keyBytes = string.IsNullOrEmpty(jwtKey)
    ? RandomNumberGenerator.GetBytes(32)
    : Encoding.UTF8.GetBytes(jwtKey);
if (keyBytes.Length < 32)
    throw new InvalidOperationException("Jwt:Key має бути не коротшим за 32 байти.");
var signingKey = new SymmetricSecurityKey(keyBytes);
builder.Services.AddSingleton(signingKey);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = "CoffeeShopApi",
            ValidAudience = "CoffeeShopApi",
            IssuerSigningKey = signingKey
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    var scheme = new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
    };
    options.AddSecurityDefinition("Bearer", scheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement { [scheme] = Array.Empty<string>() });
});

var app = builder.Build();

// Створюємо або оновлюємо базу під час запуску
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<CoffeeShopContext>().Database.Migrate();
}

if (string.IsNullOrEmpty(app.Configuration["Admin:Password"]))
    app.Logger.LogWarning("Admin:Password не заданий, вхід для адміна вимкнено.");

app.UseSerilogRequestLogging();
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["X-Frame-Options"] = "DENY";
    headers["Referrer-Policy"] = "no-referrer";
    if (!context.Request.Path.StartsWithSegments("/swagger"))
        headers["Content-Security-Policy"] = "default-src 'self'; img-src 'self' data:; frame-ancestors 'none'";
    await next();
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

// Потрібно для інтеграційних тестів
public partial class Program { }
