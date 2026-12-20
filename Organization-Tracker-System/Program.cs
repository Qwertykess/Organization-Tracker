using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Organization_Tracker_System.Models;
using Organization_Tracker_System.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<SystemDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddScoped<EmailSender>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Login";
    });

var app = builder.Build();

// DEV ONLY: seeded accounts have the fake password "fake-hash",
// so give them a real hash of "Password123!" to be able to log in
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var seedDb = scope.ServiceProvider.GetRequiredService<SystemDbContext>();
    var hasher = new PasswordHasher<UserModel>();

    var seedAccounts = seedDb.UserAccount.Where(a => a.passwordHashed == "fake-hash").ToList();
    foreach (var account in seedAccounts)
    {
        account.passwordHashed = hasher.HashPassword(new UserModel(), "Password123!");
    }
    seedDb.SaveChanges();
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();