using Banaag.Data;
using Banaag.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);
builder.Services.AddHttpContextAccessor();
var databasePath = Path.Combine(builder.Environment.ContentRootPath, "App_Data");
Directory.CreateDirectory(databasePath);
var defaultDatabaseName = builder.Environment.IsDevelopment() ? "banaag.development.db" : "banaag.db";
var connectionString = builder.Configuration.GetConnectionString("ClinicDatabase")
    ?? $"Data Source={Path.Combine(databasePath, defaultDatabaseName)}";
builder.Services.AddDbContext<ClinicDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddIdentity<ClinicUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 12;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.User.RequireUniqueEmail = true;
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
})
.AddEntityFrameworkStores<ClinicDbContext>()
.AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/Login";
    options.Cookie.Name = "Banaag.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser().Build();
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ClinicDbContext>();
    await db.Database.EnsureCreatedAsync();
    var loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();
    await ClinicDatabaseMigrator.MigrateAsync(db, loggerFactory.CreateLogger("DatabaseMigrations"));

    if (app.Environment.IsDevelopment() && bool.TryParse(app.Configuration["DevelopmentTestAccount:Enabled"], out var seedDevelopmentAccount) && seedDevelopmentAccount)
    {
        var configuredDatabase = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(connectionString).DataSource;
        var expectedDevelopmentDatabase = Path.GetFullPath(Path.Combine(databasePath, "banaag.development.db"));
        if (!Path.GetFullPath(configuredDatabase).Equals(expectedDevelopmentDatabase, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The development test account can only be seeded into App_Data\\banaag.development.db.");

        await DevelopmentAccountSeeder.EnsureCreatedAsync(
            scope.ServiceProvider.GetRequiredService<UserManager<ClinicUser>>(),
            scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>(),
            app.Configuration,
            loggerFactory.CreateLogger("DevelopmentAccountSeeder"));
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");
app.Run();
