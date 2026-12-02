using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SwapIt.BLL;
using SwapIt.BLL.Common.Options;
using SwapIt.BLL.Services.Interfaces;
using SwapIt.DAL;
using SwapIt.DAL.Data;
using SwapIt.DAL.Models;
using SwapIt.PL.BackgroundServices;
using SwapIt.PL.Middleware;
using SwapIt.PL.Services;
using System;
using System.IO;
using System.Linq;

var builder = WebApplication.CreateBuilder(args);

// 1. Data Access and Business Logic Services
builder.Services.AddBusinessServices(builder.Configuration);

// 2. PL Identity Bridge
builder.Services.AddScoped<PasswordResetMailer>();
builder.Services.AddScoped<IIdentityBridge, IdentityBridge>();

// Favorite hearts: one lookup per request tells every listing card whether it is saved by the current user
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IFavoriteStateProvider, FavoriteStateProvider>();

// Startup validation: Ensure IIdentityBridge is registered
if (builder.Services.All(s => s.ServiceType != typeof(IIdentityBridge)))
{
    throw new InvalidOperationException("IIdentityBridge is required but has not been registered in the service collection.");
}

// 3. Upload Options Configuration
builder.Services.Configure<UploadOptions>(options =>
{
    options.RootPath = builder.Environment.WebRootPath ?? Path.Combine(builder.Environment.ContentRootPath, "wwwroot");
    // Files are stored in wwwroot/uploads/<folder>/ and the storage service already adds "/uploads/" to the URL.
    // A non-empty prefix here produced broken links like /uploads/uploads/listings/xxx.jpg.
    options.RequestPath = string.Empty;
});

// 4. ASP.NET Core Identity with ApplicationUser, Guid keys, and Roles
builder.Services.AddIdentity<ApplicationUser, IdentityRole<Guid>>(options =>
{
    // Password policy: min 8, uppercase, lowercase, digit
    options.Password.RequiredLength = 8;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireDigit = true;
    options.Password.RequireNonAlphanumeric = false;

    // Lockout policy: 5 failed attempts, 10 minutes lockout, enabled for new users
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers = true;

    // User settings: unique email required
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// 5. Authentication Cookie Settings & Security Stamp Interval
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(24);
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.LogoutPath = "/Account/Logout";

    // Immediate rejection of blocked users during cookie principal validation (BR-16)
    options.Events.OnValidatePrincipal = async context =>
    {
        await SecurityStampValidator.ValidatePrincipalAsync(context);
        if (context.Principal == null)
        {
            return;
        }

        var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await userManager.GetUserAsync(context.Principal);
        if (user == null || user.IsBlocked)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        }
    };
});

builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.FromMinutes(1);
});

// 6. Global Antiforgery Filter on all POST/PUT/DELETE
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

// 7. Hosted Background Service for Order & Proposal Expiry
if (builder.Configuration.GetValue<bool>("Background:Enabled", true))
{
    builder.Services.AddHostedService<ExpiryBackgroundService>();
}

var app = builder.Build();

if (args.Contains("--validate-routes-only"))
{
    SwapIt.PL.Validation.ViewRouteValidator.ValidateViewLinks(app.Environment.ContentRootPath, app.Logger);
    return;
}

// 7. Physical Upload Directories Initialization
var webRoot = app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
var listingsUploadDir = Path.Combine(webRoot, "uploads", "listings");
var avatarsUploadDir = Path.Combine(webRoot, "uploads", "avatars");

if (!Directory.Exists(listingsUploadDir))
{
    Directory.CreateDirectory(listingsUploadDir);
}
if (!Directory.Exists(avatarsUploadDir))
{
    Directory.CreateDirectory(avatarsUploadDir);
}

// 8. Security Headers
app.UseMiddleware<SecurityHeadersMiddleware>();

// 9. Error Handling Pipeline & Development Route Validation
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    SwapIt.PL.Validation.ViewRouteValidator.ValidateViewLinks(app.Environment.ContentRootPath, app.Logger);
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/StatusCodeHandler", "?code={0}");
app.UseHttpsRedirection();
app.UseStaticFiles();

// Backward compatibility: photos saved earlier were stored with the duplicated "/uploads/uploads/..." URL.
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(Path.Combine(webRoot, "uploads")),
    RequestPath = "/uploads/uploads"
});

app.UseRouting();

// 10. Authentication & Authorization Pipeline
app.UseAuthentication();
app.UseAuthorization();

// 11. Endpoint Routing
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// 12. Database Migration & Seeding
// Applies pending migrations on startup so the database and tables are created automatically on SQL Server.
// Essential system seed (Roles, Admin, Categories, FeeSettings) runs in EVERY environment, idempotently.
// Demo data runs only when Seed:DemoData is true.
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var logger = services.GetRequiredService<ILogger<Program>>();
    try
    {
        var dbContext = services.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync();
        logger.LogInformation("Database migration applied successfully.");

        var seeder = services.GetRequiredService<DbSeeder>();
        await seeder.EnsureEssentialSeedAsync();
        await seeder.SeedDemoDataIfRequestedAsync();
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "An error occurred during database migration or seeding: {Message}", ex.Message);
    }
}

if (args.Contains("--seed-only"))
{
    return;
}

app.Run();
