using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using RegistroCivilLite.Backend.Data;

var builder = WebApplication.CreateBuilder(args);

// 1. Configuración de Base de Datos SQL Server (AWS) con variable de entorno
var connectionString = Environment.GetEnvironmentVariable("DB_CONNECTION_STRING")
    ?? Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
    ?? builder.Configuration.GetConnectionString("DefaultConnection")
    ?? builder.Configuration.GetConnectionString("RegistroCivilDb")
    ?? "Server=13.184.142.153,1433;Database=RegistroCivilLite;User Id=sa;Password=RCsa!1f2fa70bd5a03e8bfc34be5aA7;TrustServerCertificate=True;Encrypt=False;";

builder.Services.AddDbContext<RegistroDbContext>(options =>
{
    options.UseSqlServer(connectionString);
});

// Configurar puerto de escucha (8084 por defecto según protocolo UTLVTE)
var listenPort = Environment.GetEnvironmentVariable("PORT") ?? "8084";
var urls = Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? $"http://+:{listenPort}";
builder.WebHost.UseUrls(urls);

// 2. Controladores con soporte para serialización limpia y sin ciclos
builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.JsonSerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
    });

// 3. Autenticación con JWT (con variable de entorno JWT_SECRET)
var jwtKey = Environment.GetEnvironmentVariable("JWT_SECRET")
    ?? builder.Configuration["Jwt:Key"] 
    ?? "UTLVTE_Entidad4_RegistroCivil_2026_SecretKey_Segura!";
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "RegistroCivilLite";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "RegistroCivilLiteApp";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false;
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
});

builder.Services.AddAuthorization();

// 4. Configuración de CORS amplio para Interoperabilidad
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// 5. Configuración de Swagger / OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Entidad 4 - Registro Civil Lite API",
        Version = "v1",
        Description = "API REST de Interoperabilidad y Servicios Ciudadanos de la Dirección General de Registro Civil (Entidad 4)."
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Autorización JWT vía header. Ejemplo: 'Bearer {token}'",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// NOTA OBLIGATORIA: Por regla estricta del proyecto, NUNCA se ejecutan migraciones automáticas
// ni EnsureCreated() aquí, preservando la integridad de la base de datos en AWS.

app.UseCors("AllowAll");

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Registro Civil Lite API v1");
    c.RoutePrefix = "swagger";
});

// 6. Servir archivos estáticos del Frontend (HTML, CSS, JS compilado de TypeScript)
var frontendWwwroot = Path.Combine(builder.Environment.ContentRootPath, "Frontend", "wwwroot");
if (Directory.Exists(frontendWwwroot))
{
    app.UseDefaultFiles(new DefaultFilesOptions
    {
        FileProvider = new PhysicalFileProvider(frontendWwwroot),
        RequestPath = ""
    });

    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(frontendWwwroot),
        RequestPath = ""
    });
}
else
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

// Redirección SPA hacia index.html si no es una ruta de API o Swagger
app.MapFallbackToFile("index.html", new StaticFileOptions
{
    FileProvider = Directory.Exists(frontendWwwroot)
        ? new PhysicalFileProvider(frontendWwwroot)
        : null
});

app.Run();
