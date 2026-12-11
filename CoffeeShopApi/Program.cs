using System.Security.Cryptography;
using System.Text;
using CoffeeShopApi.Data;
using CoffeeShopApi.Middlewares;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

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

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

// Створюємо або оновлюємо базу під час запуску
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<CoffeeShopContext>().Database.Migrate();
}

if (string.IsNullOrEmpty(app.Configuration["Admin:Password"]))
    app.Logger.LogWarning("Admin:Password не заданий, вхід для адміна вимкнено.");

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
