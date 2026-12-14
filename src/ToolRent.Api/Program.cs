using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;
using ToolRent.Api.Middleware;
using ToolRent.Api.Models;
using ToolRent.Api.Repositories;

var builder = WebApplication.CreateBuilder(args);

// ==================================================================
// 1) REGISTRO DE SERVICIOS (Dependency Injection, con sus scopes)
// ==================================================================

// DbContext: AddScoped (por defecto en AddDbContext) → una instancia por petición HTTP
var connectionString = builder.Configuration.GetConnectionString("ToolRentDb")
    ?? Environment.GetEnvironmentVariable("TOOLRENT_CONNECTIONSTRING")
    ?? throw new InvalidOperationException(
        "Falta la cadena de conexión. Define la variable de entorno TOOLRENT_CONNECTIONSTRING (ver README).");

builder.Services.AddDbContext<ToolRentDbContext>(options =>
    options.UseSqlServer(connectionString));

// Repositorios: también Scoped (viven lo que dura la petición y comparten el DbContext)
builder.Services.AddScoped<IHerramientaRepository, HerramientaRepository>();
builder.Services.AddScoped<IArriendoRepository, ArriendoRepository>();
builder.Services.AddScoped<IMantencionRepository, MantencionRepository>();
builder.Services.AddScoped<ICategoriaRepository, CategoriaRepository>();
builder.Services.AddScoped<IClienteRepository, ClienteRepository>();
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();

// Autenticación JWT: valida firma, emisor, audiencia y expiración
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? Environment.GetEnvironmentVariable("TOOLRENT_JWT_KEY")
    ?? throw new InvalidOperationException(
        "Falta la clave JWT. Define la variable de entorno TOOLRENT_JWT_KEY (ver README).");

// Propaga la clave resuelta a la configuración para que los controladores
// (AuthController) la lean siempre del mismo lugar, venga de donde venga.
builder.Configuration["Jwt:Key"] = jwtKey;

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
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });

builder.Services.AddAuthorization();

// Swagger / OpenAPI (documentación automática) con soporte del token Bearer
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "ToolRent API",
        Version = "v1",
        Description = "API RESTful para la gestión de arriendo y mantenimiento de herramientas industriales."
    });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Pega aquí solo el token obtenido en POST /api/v1/Auth/login"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

builder.Services.AddControllers();

var app = builder.Build();

// ==================================================================
// 2) PIPELINE DE MIDDLEWARE — el orden importa
// ==================================================================

// Middleware propio: registra método, ruta, código y duración de cada petición
app.UseMiddleware<RequestLoggingMiddleware>();

app.UseAuthentication();  // ¿quién eres? (valida el JWT y arma el ClaimsPrincipal)
app.UseAuthorization();   // ¿qué puedes hacer? ([Authorize] / [Authorize(Roles=...)])

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "ToolRent API v1");
    });
}

app.UseHttpsRedirection();
app.MapControllers();

// ==================================================================
// 3) ARRANQUE: aplicar migraciones y sembrar datos base
// ==================================================================

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ToolRentDbContext>();

    if (db.Database.IsRelational())
        db.Database.Migrate();     // SQL Server: aplica migraciones pendientes (crea la BD si no existe)
    else
        db.Database.EnsureCreated(); // pruebas InMemory: crea el esquema y aplica los HasData (roles, categorías)

    // Seed del usuario administrador (contraseña por variable de entorno)
    if (!db.Usuarios.Any(u => u.IdRolNavigation!.Nombre == "Administrador"))
    {
        var adminPassword = Environment.GetEnvironmentVariable("TOOLRENT_ADMIN_PASSWORD") ?? "Admin2026*";
        db.Usuarios.Add(new Usuario
        {
            Nombre = "Administrador ToolRent",
            Email = "admin@toolrent.cl",
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword),
            IdRol = 1
        });
        db.SaveChanges();
        Console.WriteLine(">> Usuario administrador sembrado: admin@toolrent.cl");
    }
}

app.Run();

// Necesario para que las pruebas de integración (WebApplicationFactory<Program>) vean la clase
public partial class Program { }
