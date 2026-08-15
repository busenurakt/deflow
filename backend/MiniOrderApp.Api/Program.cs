using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniOrderApp.Api.Data;
using MiniOrderApp.Api.Services;

var builder = WebApplication.CreateBuilder(args);

var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddMemoryCache();
builder.Services.AddCors();

builder.Services.AddDbContext<AppDbContext>(options =>
{
    var provider = builder.Configuration.GetValue<string>("DatabaseProvider") ?? "PostgreSQL";
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

    if (provider.Equals("SQLite", StringComparison.OrdinalIgnoreCase))
    {
        options.UseSqlite(connectionString);
        return;
    }

    options.UseNpgsql(connectionString);
});

builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IAdminService, AdminService>();

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var problem = new ValidationProblemDetails(context.ModelState)
        {
            Title = "Validation failed",
            Status = StatusCodes.Status400BadRequest,
            Detail = "One or more request values are invalid."
        };

        return new BadRequestObjectResult(problem);
    };
});

var app = builder.Build();

if (app.Environment.IsProduction())
{
    var tokenSigningKey = app.Configuration["Auth:TokenSigningKey"];
    if (string.IsNullOrWhiteSpace(tokenSigningKey) ||
        tokenSigningKey.Contains("development-only", StringComparison.OrdinalIgnoreCase) ||
        tokenSigningKey.Length < 32)
    {
        throw new InvalidOperationException("Production requires a strong Auth__TokenSigningKey environment variable.");
    }

    var productionConnectionString = app.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(productionConnectionString) ||
        productionConnectionString.Contains("localhost", StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException("Production requires a remote PostgreSQL ConnectionStrings__DefaultConnection value.");
    }
}

using (var scope = app.Services.CreateScope())
{
    var applyMigrations = app.Configuration.GetValue("ApplyMigrationsOnStartup", true);
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    if (applyMigrations)
    {
        db.Database.Migrate();
    }

    var includeDemoData = app.Environment.IsDevelopment() &&
        app.Configuration.GetValue("SeedDemoData", true);
    await DatabaseSeeder.SeedProductsAsync(db, includeDemoData);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

var allowedOrigins = app.Configuration
    .GetSection("Frontend:AllowedOrigins")
    .Get<string[]>()?
    .Where(origin => !string.IsNullOrWhiteSpace(origin))
    .ToArray() ?? [];

if (allowedOrigins.Length == 0)
{
    allowedOrigins =
    [
        "http://localhost:5173",
        "https://localhost:5173",
        "http://127.0.0.1:5173",
        "https://127.0.0.1:5173"
    ];
}

app.UseCors(policy => policy
    .AllowAnyHeader()
    .AllowAnyMethod()
    .WithOrigins(allowedOrigins));

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "deflow-api",
    checkedAtUtc = DateTimeOffset.UtcNow
}));
app.MapControllers();
app.Run();

public partial class Program;
