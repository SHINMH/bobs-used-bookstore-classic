using BobsBookstoreClassic.Data;
using Bookstore.Data;
using Bookstore.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using System.IO;

var builder = WebApplication.CreateBuilder(args);

// Initialize BookstoreConfiguration from IConfiguration
BookstoreConfiguration.Initialize(builder.Configuration);

// Load SSM parameters if configured
await ConfigurationSetup.ConfigureConfigurationAsync();

// Configure logging
LoggingSetup.ConfigureLogging(builder.Logging);

// Configure services
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<Microsoft.AspNetCore.Mvc.Authorization.AuthorizeFilter>();
});

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(BookstoreConfiguration.GetConnectionString("BookstoreDatabaseConnection")));

// Configure authentication
AuthenticationConfig.ConfigureAuthentication(builder.Services);

// Register application services
DependencyInjectionSetup.ConfigureDependencyInjection(builder.Services, builder.Environment);

builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// Ensure database is created and seeded
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.EnsureCreated();
    await BookstoreDbSeeder.SeedAsync(db);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();

// Serve Content folder (CSS, images)
if (Directory.Exists(Path.Combine(builder.Environment.ContentRootPath, "Content")))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(Path.Combine(builder.Environment.ContentRootPath, "Content")),
        RequestPath = "/Content"
    });
}

// Serve Scripts folder
if (Directory.Exists(Path.Combine(builder.Environment.ContentRootPath, "Scripts")))
{
    app.UseStaticFiles(new StaticFileOptions
    {
        FileProvider = new PhysicalFileProvider(Path.Combine(builder.Environment.ContentRootPath, "Scripts")),
        RequestPath = "/Scripts"
    });
}

app.UseRouting();

// Configure authentication middleware
AuthenticationConfig.UseAuthentication(app);

app.MapControllerRoute(
    name: "Admin",
    pattern: "Admin/{controller=Dashboard}/{action=Index}/{id?}",
    defaults: new { area = "Admin" },
    constraints: new { },
    dataTokens: new { area = "Admin" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
