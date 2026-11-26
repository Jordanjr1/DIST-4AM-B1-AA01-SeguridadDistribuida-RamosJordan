using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Notificaciones.Api.Data;
using Notificaciones.Api.Filters;
using Notificaciones.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Configuración de Base de Datos aislada (NotificacionesDB)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Server=JR\\JORDAN;Database=NotificacionesDB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true";

builder.Services.AddDbContext<NotificacionesDbContext>(options =>
    options.UseSqlServer(connectionString));

// Registro de servicios
builder.Services.AddScoped<ApiKeyAuthFilter>();
builder.Services.AddScoped<IEmailSenderService, EmailSenderService>();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Configuración de Swagger con soporte para X-Internal-Api-Key
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Notificaciones.Api - Seguridad Distribuida",
        Version = "v1",
        Description = "Microservicio interno para envío de correos y auditoría de notificaciones. Protegido por X-Internal-Api-Key."
    });

    c.AddSecurityDefinition("ApiKey", new OpenApiSecurityScheme
    {
        Description = "Clave interna requerida en el header 'X-Internal-Api-Key' para autorizar llamadas inter-servicio.",
        Type = SecuritySchemeType.ApiKey,
        Name = "X-Internal-Api-Key",
        In = ParameterLocation.Header,
        Scheme = "ApiKeyScheme"
    });

    var keyRequirement = new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "ApiKey"
                },
                In = ParameterLocation.Header
            },
            new List<string>()
        }
    };
    c.AddSecurityRequirement(keyRequirement);
});

// Configuración CORS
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
        var db = scope.ServiceProvider.GetRequiredService<NotificacionesDbContext>();
        db.Database.Migrate();
        logger.LogInformation("Base de datos NotificacionesDB migrada correctamente con EF Core.");
    }
    catch (Exception ex)
    {
        logger.LogWarning("Aviso al migrar NotificacionesDB: {Message}.", ex.Message);
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Notificaciones.Api v1");
        c.RoutePrefix = "swagger";
    });
}

app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

// Redireccionar raíz a Swagger automáticamente
app.MapGet("/", () => Results.Redirect("/swagger"));

app.Run();
