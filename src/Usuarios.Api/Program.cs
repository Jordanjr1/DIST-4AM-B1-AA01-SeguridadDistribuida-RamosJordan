using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Usuarios.Api.Data;
using Usuarios.Api.Filters;
using Usuarios.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Configuración de Base de Datos aislada (UsuariosDB)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Server=JR\\JORDAN;Database=UsuariosDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true";

builder.Services.AddDbContext<UsuariosDbContext>(options =>
    options.UseSqlServer(connectionString));

// Configuración de Autenticación JWT Bearer
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
{
    // Clave de respaldo para desarrollo si no se ha configurado user-secrets aún
    jwtKey = "SECRETO_TEMPORAL_DEV_DEBE_CONFIGURARSE_VIA_USER_SECRETS_OBLIGATORIAMENTE_12345";
}
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "SeguridadDistribuida.Auth";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "SeguridadDistribuida.Clients";

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false; // Permite pruebas locales
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        ValidateIssuer = true,
        ValidIssuer = jwtIssuer,
        ValidateAudience = true,
        ValidAudience = jwtAudience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero
    };
});

builder.Services.AddAuthorization();

// HttpClient para comunicación con Notificaciones.Api
builder.Services.AddHttpClient("NotificacionesClient", client =>
{
    var notificacionesUrl = builder.Configuration["Services:NotificacionesUrl"] ?? "https://localhost:7013/";
    client.BaseAddress = new Uri(notificacionesUrl);
    client.Timeout = TimeSpan.FromSeconds(5);
    var apiKey = builder.Configuration["InternalSecurity:ApiKey"] ?? string.Empty;
    if (!string.IsNullOrEmpty(apiKey))
    {
        client.DefaultRequestHeaders.Add("X-Internal-Api-Key", apiKey);
    }
});

// Registro de servicios y filtros
builder.Services.AddScoped<ApiKeyAuthFilter>();
builder.Services.AddScoped<INotificacionesClientService, NotificacionesClientService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Configuración de Swagger con soporte para JWT y X-Internal-Api-Key
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Usuarios.Api - Seguridad Distribuida",
        Version = "v1",
        Description = "Microservicio de gestión de perfiles de usuario e historial de modificaciones. Protegido por JWT Bearer y X-Internal-Api-Key."
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "Ingresa el token JWT en el formato: Bearer {tu_token}",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });

    c.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Description = "Clave interna requerida en el header 'X-Internal-Api-Key' para el endpoint /api/usuarios/interno.",
        Type = SecuritySchemeType.ApiKey,
        Name = "X-Internal-Api-Key",
        In = ParameterLocation.Header,
        Scheme = "ApiKeyScheme"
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
        },
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "ApiKey"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Habilitar CORS para pruebas frontend locales
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Auto-aplicar migraciones EF Core Code-First si no se han aplicado
using (var scope = app.Services.CreateScope())
{
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        var db = scope.ServiceProvider.GetRequiredService<UsuariosDbContext>();
        db.Database.Migrate();
        logger.LogInformation("Base de datos UsuariosDB migrada correctamente con EF Core.");
    }
    catch (Exception ex)
    {
        logger.LogWarning("Aviso al migrar UsuariosDB: {Message}.", ex.Message);
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Usuarios.Api v1");
        c.RoutePrefix = "swagger";
    });
}

app.UseCors("AllowAll");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Redireccionar raíz a Swagger automáticamente
app.MapGet("/", () => Results.Redirect("/swagger"));

app.Run();
