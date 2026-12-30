using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using RestaurantHub.Application.Interfaces;
using RestaurantHub.Infrastructure.Identity;
using RestaurantHub.Infrastructure.Persistence;
using RestaurantHub.Infrastructure.Services;
using System.Security.Claims;
using RestaurantHub.API.Data;
using RestaurantHub.API.Hubs;
using RestaurantHub.API.Middleware;
using RestaurantHub.API.Services;
using System.Text;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactFrontend", policy =>
    {
        policy
            .WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});
// Register API controllers
builder.Services.AddControllers();
builder.Services.AddSignalR();
// Register Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Define JWT Bearer authentication.
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Enter your JWT access token."
    });

    // Add the Bearer authentication requirement.
    options.AddSecurityRequirement(document =>
        new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
});

// Database connection
var connectionString =
    builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Database connection string not found.");

var sql = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(connectionString);
var azureSql = sql.DataSource.Split(',')[0].Trim().EndsWith(".database.windows.net", StringComparison.OrdinalIgnoreCase);
if (azureSql)
{
    if (string.IsNullOrWhiteSpace(sql.InitialCatalog) || sql.InitialCatalog.Equals("master", StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Set Database in ConnectionStrings__DefaultConnection to the RestaurantHub application database.");
    sql.PersistSecurityInfo = false;
    sql.MinPoolSize = 0;
    connectionString = sql.ConnectionString;
}
builder.Services.AddDbContext<RestaurantDbContext>(options =>
    options.UseSqlServer(connectionString, sql =>
    {
        sql.EnableRetryOnFailure(
            maxRetryCount: 6,
            maxRetryDelay: TimeSpan.FromSeconds(15),
            errorNumbersToAdd: new[] { 40613 });

        sql.CommandTimeout(60);
    }));

// Register application services
builder.Services.AddScoped<IRestaurantService, RestaurantService>();
builder.Services.AddScoped<IMenuItemService, MenuItemService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IManagerOrderService,ManagerOrderService>();
builder.Services.AddScoped<IChefAssignmentService, ChefAssignmentService>();
builder.Services.AddScoped<IChefOrderService, ChefOrderService>();
builder.Services.AddScoped<IOrderNotificationService,OrderNotificationService>();
builder.Services.AddScoped<IInvoiceService, InvoiceService>();
builder.Services.AddScoped<IInvoicePdfService, InvoicePdfService>();
builder.Services.AddScoped<IRestaurantGstService,RestaurantGstService>();
// Configure ASP.NET Core Identity
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<RestaurantDbContext>()
    .AddDefaultTokenProviders();
builder.Services.AddScoped<ITokenService, JwtTokenService>();

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT key is missing.");

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("JWT issuer is missing.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("JWT audience is missing.");

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme =
            JwtBearerDefaults.AuthenticationScheme;

        options.DefaultChallengeScheme =
            JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtIssuer,

            ValidateAudience = true,
            ValidAudience = jwtAudience,

            ValidateLifetime = true,

            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Convert.FromBase64String(jwtKey)),

            RoleClaimType = ClaimTypes.Role,
            NameClaimType = ClaimTypes.Name,

            ClockSkew = TimeSpan.FromMinutes(1)
        };

        // SignalR: Read JWT from the query string for the OrderHub.
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var requestPath = context.HttpContext.Request.Path;

                if (!string.IsNullOrEmpty(accessToken) &&
                    requestPath.StartsWithSegments("/hubs/orders"))
                {
                    context.Token = accessToken;
                }

                return Task.CompletedTask;
            }
        };
    });

var app = builder.Build();
app.UseMiddleware<ErrorHandlingMiddleware>();
async Task InitializeDatabaseAsync()
{
    // Seed application roles
    using (var scope = app.Services.CreateScope())
    {
        if (builder.Configuration.GetValue<bool>("Database:ApplyMigrations"))
        {
            var database = scope.ServiceProvider.GetRequiredService<RestaurantDbContext>();
            await database.Database.MigrateAsync();
        }

        var roleManager = scope.ServiceProvider
            .GetRequiredService<RoleManager<IdentityRole>>();

        string[] roles =
        {
            "Customer",
            "Manager",
            "Chef",
            "PlatformAdmin"
        };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                var result = await roleManager.CreateAsync(
                    new IdentityRole(role));

                if (!result.Succeeded)
                {
                    throw new Exception(
                        $"Failed to create role {role}: " +
                        string.Join(", ", result.Errors.Select(e => e.Description)));
                }
            }
        }
    }
    if (!args.Contains("--create-admin"))
        await IdentitySeeder.SeedAdminAsync(app.Services, builder.Configuration);
}

if (args.Contains("--create-admin"))
{
    await InitializeDatabaseAsync();
    Console.Write("New admin email: ");
    var email = Console.ReadLine()?.Trim();
    if (string.IsNullOrWhiteSpace(email)) throw new ArgumentException("Email is required.");
    Console.Write("New admin password (hidden): ");
    var password = new StringBuilder();
    ConsoleKeyInfo key;
    while ((key = Console.ReadKey(true)).Key != ConsoleKey.Enter)
    {
        if (key.Key == ConsoleKey.Backspace && password.Length > 0) password.Length--;
        else if (!char.IsControl(key.KeyChar)) password.Append(key.KeyChar);
    }
    Console.WriteLine();
    if (password.Length < 8) throw new ArgumentException("Use at least eight characters.");
    builder.Configuration["BootstrapAdmin:Email"] = email;
    builder.Configuration["BootstrapAdmin:Password"] = password.ToString();
    await IdentitySeeder.SeedAdminAsync(app.Services, builder.Configuration);
    return;
}

if (!azureSql)
{
    await InitializeDatabaseAsync();
}
else
{
    // Serve static files immediately. Share one initialization across concurrent API requests.
    var gate = new SemaphoreSlim(1, 1);
    var initialized = false;
    var retryAfter = DateTimeOffset.MinValue;
    app.Use(async (context, next) =>
    {
        var path = context.Request.Path;
        if (!Volatile.Read(ref initialized) &&
            (path.StartsWithSegments("/api") || path.StartsWithSegments("/hubs") || path == "/health/ready"))
        {
            await gate.WaitAsync(context.RequestAborted);
            try
            {
                if (!initialized && DateTimeOffset.UtcNow >= retryAfter)
                {
                    try
                    {
                        await InitializeDatabaseAsync();
                        Volatile.Write(ref initialized, true);
                    }
                    catch (Exception ex)
                    {
                        app.Logger.LogError(ex, "Database initialization failed. A later request can retry.");
                        retryAfter = DateTimeOffset.UtcNow.AddSeconds(30);
                    }
                }
                if (!initialized)
                {
                    context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                    context.Response.Headers.RetryAfter = "30";
                    await context.Response.WriteAsJsonAsync(new { message = "Database unavailable. Please try again in 30 seconds." });
                    return;
                }
            }
            finally
            {
                gate.Release();
            }
        }
        await next();
    });
}
app.MapGet("/health/live", () => Results.Ok(new { status = "live" }));
// Configure Swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
if (app.Environment.IsDevelopment()) app.UseCors("ReactFrontend");
app.UseDefaultFiles();
app.UseStaticFiles();

// Configure middleware
app.UseAuthentication();
app.UseAuthorization();

// Map controllers
app.MapControllers();
app.MapHub<OrderHub>("/hubs/orders");
app.MapGet("/health/ready", async (RestaurantDbContext db, CancellationToken ct) =>
    await db.Database.CanConnectAsync(ct)
        ? Results.Ok(new { status = "ready" })
        : Results.StatusCode(503));
app.MapFallback("/api/{**path}", () => Results.NotFound());
app.MapFallback("/hubs/{**path}", () => Results.NotFound());
app.MapFallbackToFile("index.html", new StaticFileOptions
{
    OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "no-cache"
});
app.Run();
