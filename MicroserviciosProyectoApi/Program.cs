using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Proyecto.Models;
using Proyecto.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddControllers();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<ProyectoContext>(options => options.UseMySQL(connectionString!));

builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<FileStorage>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = TokenService.BuildParameters(builder.Configuration);
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var principal = context.Principal;

            // Los refresh tokens no sirven como access token.
            if (principal == null || principal.FindFirst("is_access")?.Value != "True")
            {
                context.Fail("Invalid Token");
                return;
            }

            // Un usuario desactivado pierde el acceso inmediatamente.
            var idClaim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            var db = context.HttpContext.RequestServices.GetRequiredService<ProyectoContext>();
            if (!int.TryParse(idClaim, out var userId) ||
                !await db.Users.AnyAsync(u => u.Id == userId && u.IsActive))
            {
                context.Fail("User inactive");
            }
        }
    };
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireClaim(ClaimTypes.Role, "True"));
});

var allowOriginApp = "_allowOriginApp";
var origins = (builder.Configuration["Cors:Origins"] ?? "http://localhost:5173")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

builder.Services.AddCors(options =>
{
    options.AddPolicy(name: allowOriginApp, policy =>
    {
        policy.WithOrigins(origins)
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials()
              .WithExposedHeaders("Content-Disposition");
    });
});

var app = builder.Build();

// Crear la base de datos (con reintentos mientras MySQL arranca) y sembrar el primer admin.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ProyectoContext>();

    for (var attempt = 1; ; attempt++)
    {
        try
        {
            await db.Database.EnsureCreatedAsync();
            break;
        }
        catch when (attempt < 30)
        {
            app.Logger.LogWarning("Base de datos no disponible, reintentando ({Attempt}/30)...", attempt);
            await Task.Delay(2000);
        }
    }

    if (!await db.Users.AnyAsync())
    {
        var cfg = app.Configuration;
        db.Users.Add(new User
        {
            Name = "Administrador",
            Email = (cfg["SeedAdmin:Email"] ?? "admin@repositorio.local").ToLowerInvariant(),
            Password = BCrypt.Net.BCrypt.HashPassword(cfg["SeedAdmin:Password"] ?? "Admin12345!"),
            BirthDate = new DateTime(2000, 1, 1),
            IsAdmin = true,
            IsActive = true
        });
        await db.SaveChangesAsync();
        app.Logger.LogInformation("Usuario administrador inicial creado.");
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseCors(allowOriginApp);
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
