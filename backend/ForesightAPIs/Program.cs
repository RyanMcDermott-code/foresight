using ForesightDAL.DALs;
using ForesightDAL.DBContexts;
using ForesightServices.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();

// Database configuration
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection") ??
        throw new InvalidOperationException("Connection string 'DefaultConnection' not found."),
        sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(30),
                errorNumbersToAdd: null);
            sqlOptions.MigrationsAssembly("ForesightDAL");
        }));

// Register services
builder.Services.AddScoped<ShopifyDAL>();
builder.Services.AddScoped<AiDAL>();
builder.Services.AddScoped<IDataCollectionService, DataCollectionService>();
builder.Services.AddScoped<IRecommendationService, RecommendationService>();
builder.Services.AddScoped<IStoreService, StoreService>();
builder.Services.AddScoped<IAiService, AiService>();
builder.Services.AddScoped<IAiDAL, AiDAL>();
builder.Services.AddScoped<IShopifyService, ShopifyService>();
builder.Services.AddHttpClient();
builder.Services.AddSingleton(builder.Configuration);

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowShopify", policy =>
    {
        policy
            // SECURITY: In production, specify exact origins instead of allowing all
            // Example origins for development:
            //.WithOrigins(
            //    "https://your-store.myshopify.com",
            //    "http://localhost:8080",
            //    "http://localhost:3000"
            //)
            .SetIsOriginAllowed(_ => true) // WARNING: Allow all origins - use only in development
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});
builder.Services.AddMemoryCache();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

app.UseRouting();

// Apply CORS middleware
app.UseCors("AllowShopify");

app.UseStaticFiles();

// Map controllers
app.MapControllers();


// Initialize Database
try
{
    using var scope = app.Services.CreateScope();
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    logger.LogInformation("Checking database connection...");

    if (await dbContext.Database.CanConnectAsync())
    {
        logger.LogInformation("Database exists, checking for pending migrations...");

        if ((await dbContext.Database.GetPendingMigrationsAsync()).Any())
        {
            logger.LogInformation("Applying pending migrations...");
            await dbContext.Database.MigrateAsync();
            logger.LogInformation("Migrations applied successfully");
        }
        else
        {
            logger.LogInformation("Database is up to date, no migrations needed");
        }
    }
    else
    {
        logger.LogInformation("Database does not exist, creating new database...");
        await dbContext.Database.MigrateAsync();
        logger.LogInformation("Database created and migrations applied successfully");
    }
}
catch (Exception ex)
{
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    logger.LogError(ex, "An error occurred while initializing the database");
    if (app.Environment.IsDevelopment())
    {
        logger.LogWarning("Development environment detected. Application will continue despite database initialization error");
    }
}


app.MapGet("/health", async (AppDbContext dbContext, ILogger<Program> logger) =>
{
    try
    {
        if (await dbContext.Database.CanConnectAsync())
        {
            return Results.Ok(new { status = "healthy", message = "Database connection successful" });
        }

        var response = new { status = "unhealthy", message = "Database connection failed" };
        return Results.Json(response, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Health check failed");
        var response = new { status = "unhealthy", error = ex.Message };
        return Results.Json(response, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});


app.Run();