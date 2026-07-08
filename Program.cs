using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MyPortal.Authorization;
using MyPortal.Data;
using MyPortal.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ASP.NET Core Identity (users + roles stored via AppDbContext)
builder.Services.AddIdentity<IdentityUser, IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

// ADO.NET product service
builder.Services.AddScoped<IProductService, AdoNetProductService>();

// Custom authorization policies
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireAdminOrManager",
        policy => policy.RequireRole("Admin", "Manager"));

    options.AddPolicy("HasEmailClaim",
        policy => policy.RequireClaim("email"));

    // policy with a custom requirement
    options.AddPolicy("AtLeast18",
        policy => policy.AddRequirements(new MinimumAgeRequirement(18)));
});

// Register the handler for the custom requirement
builder.Services.AddSingleton<IAuthorizationHandler, MinimumAgeHandler>();

builder.Services.AddControllersWithViews();

var app = builder.Build();

// Seed default roles and an admin user at startup.
using (var scope = app.Services.CreateScope())
{
    await SeedData.EnsureDatabaseUpdatedAsync(scope.ServiceProvider);
    await SeedData.SeedRolesAndAdminAsync(scope.ServiceProvider);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();   // must come before UseAuthorization
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
