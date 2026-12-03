using MatesPirru.Backend.Service;
using MatesPirru.Backend.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using System.Security.Claims;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRateLimiter(options =>
{
    // Respuesta personalizada cuando alguien supera el límite
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsJsonAsync(
            new { mensaje = "Demasiados intentos de compra. Por favor, esperá un minuto antes de volver a intentar." },
            cancellationToken
        );
    };

    // Límite de 5 peticiones por minuto separado por IP
    options.AddPolicy("PoliticaPedidos", httpContext =>
    {
        var ipCliente = httpContext.Connection.RemoteIpAddress?.ToString() ?? "ip-desconocida";

        return RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: ipCliente,
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0 // Rechaza de inmediato sin dejar peticiones en cola
            }
        );
    });
});
    

// Agregamos los recepcionistas (Controllers) y manejamos ciclos de referencias
builder.Services.AddControllers().AddJsonOptions(options =>
{
 
    options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
});

// Generador de la API (Nativo de .NET 9)
builder.Services.AddOpenApi();

// ==========================================
// CONEXIÓN A AZURE SQL (Actualizado desde SQLite)
// ==========================================
builder.Services.AddDbContext<MatesPirru.Backend.Data.AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("ConexionSQL"), sqlOptions =>
    {
        sqlOptions.EnableRetryOnFailure();
    }));

// Inyección de dependencias de los servicios
builder.Services.AddScoped<IProductoService, ProductoService>();
builder.Services.AddScoped<ICategoriaService, CategoriaService>();
builder.Services.AddScoped<IUsuarioService, UsuarioService>();
builder.Services.AddScoped<IPedidoService, PedidoService>();

// Configuración de Autenticación JWT
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!)),
            RoleClaimType = ClaimTypes.Role
        };
    });

// Configuración de CORS para React
builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirReact", app =>
    {
        app.AllowAnyOrigin()
           .AllowAnyHeader()
           .AllowAnyMethod();
    });
});

var app = builder.Build();

// Interfaz visual de documentación moderna (Scalar) en entorno de desarrollo
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}



app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseCors("PermitirReact");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

try
{
    app.MapControllers();
}
catch (System.Reflection.ReflectionTypeLoadException ex)
{
    foreach (var subEx in ex.LoaderExceptions)
    {
        Console.WriteLine($"---> ERROR DETALLADO: {subEx.Message}");
    }
    throw;
}

app.Run();