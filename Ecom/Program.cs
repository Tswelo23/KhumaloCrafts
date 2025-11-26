using Ecom.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<IdentityUser>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

// ✅ ENHANCED MIGRATION CODE
try
{
    using var scope = app.Services.CreateScope();
    var services = scope.ServiceProvider;
    var context = services.GetRequiredService<ApplicationDbContext>();
    var logger = services.GetRequiredService<ILogger<Program>>();

    logger.LogInformation("Checking for pending migrations...");

    // Get all pending migrations
    var pendingMigrations = await context.Database.GetPendingMigrationsAsync();
    var pendingMigrationsList = pendingMigrations.ToList();

    if (pendingMigrationsList.Any())
    {
        logger.LogInformation($"Found {pendingMigrationsList.Count} pending migrations: {string.Join(", ", pendingMigrationsList)}");
        logger.LogInformation("Applying migrations...");

        await context.Database.MigrateAsync();

        logger.LogInformation("All migrations applied successfully!");
    }
    else
    {
        logger.LogInformation("No pending migrations found.");
    }
}
catch (Exception ex)
{
    var logger = app.Logger;
    logger.LogError(ex, "❌ FAILED to apply database migrations.");
    // Don't throw - let the app start so we can see the error page
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

app.Run();