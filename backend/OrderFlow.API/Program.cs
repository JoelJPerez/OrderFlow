using System.Text;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using OrderFlow.API.Authorization;
using OrderFlow.API.Hosting;
using OrderFlow.Application;
using OrderFlow.Infrastructure;
using OrderFlow.Infrastructure.Persistence;

// "migrate [--seed]": aplica las migraciones de las dos bases (y opcionalmente los datos demo)
// y termina, sin levantar Kestrel ni el sync. Es el paso de despliegue que corre antes de la
// nueva versión (servicio migrator en Docker Compose, tarea ECS de una sola ejecución en AWS).
var migrateCommand = args is ["migrate", ..];
var seedOnMigrate = migrateCommand && args.Contains("--seed");
if (migrateCommand)
    args = args.Skip(1).Where(arg => arg != "--seed").ToArray();

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// Enums como texto en JSON ("Confirmed" en vez de 1): contrato legible para el frontend
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Pega solo el token (sin 'Bearer ')."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

var jwt = builder.Configuration.GetSection("Jwt");
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt["Issuer"],
            ValidAudience = jwt["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwt["Secret"]!))
        };
    });

builder.Services.AddAuthorizationBuilder().AddOrderFlowPolicies();

// Forwarded headers y CORS por configuración. En Development el servidor de Vite corre en otro
// origen (localhost:5173); en producción el SPA y la API comparten origen.
builder.Services.AddOrderFlowProxyAndCors();

var app = builder.Build();

if (migrateCommand)
{
    await app.Services.InitializeDatabaseAsync(applyMigrations: true, seedDemoData: seedOnMigrate);
    return;
}

// Falla al arrancar, no en el primer login: en producción el secreto llega por variable de entorno
if (app.Configuration["Jwt:Secret"] is not { Length: >= 32 })
    throw new InvalidOperationException(
        "Falta 'Jwt:Secret' o tiene menos de 32 caracteres (en contenedores: variable Jwt__Secret).");

// Base de datos: en Development se aplican las migraciones y se cargan datos demo al
// arrancar (clonar + docker compose + F5). En producción las aplica el comando "migrate",
// porque con varias instancias cada una intentaría migrar al arrancar.
var applyMigrations = app.Configuration.GetValue<bool?>("Database:MigrateOnStartup")
                      ?? app.Environment.IsDevelopment();
var seedDemoData = app.Configuration.GetValue<bool?>("Database:SeedDemoData")
                   ?? app.Environment.IsDevelopment();
await app.Services.InitializeDatabaseAsync(applyMigrations, seedDemoData);

// Primero: todo lo demás (logs, esquema, IP del cliente) debe ver los valores del cliente real
app.UseOrderFlowForwardedHeaders();

app.UseMiddleware<OrderFlow.API.Middleware.ExceptionHandlingMiddleware>();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseOrderFlowCors();

// Sin UseHttpsRedirection: TLS termina en el proxy (CloudFront/ALB), que ya redirige a HTTPS

app.UseAuthentication();   // antes de UseAuthorization, siempre

app.UseAuthorization();

app.MapOrderFlowHealthChecks();
app.MapControllers();

app.Run();

// Expone la clase Program a los tests de integración (WebApplicationFactory<Program>)
public partial class Program { }
