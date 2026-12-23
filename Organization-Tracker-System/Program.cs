using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Organization_Tracker_System.Data;
using Organization_Tracker_System.Models;
using Organization_Tracker_System.Services;
using Organization_Tracker_System.Models.Enums;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<SystemDbContext>(options =>
    options.UseSqlServer(connectionString));

// accounts: login, register, email verification
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IEmailSender, EmailSender>();
builder.Services.AddSingleton<IPasswordHasher<UserModel>, PasswordHasher<UserModel>>();

// public events pages: browsing and joining (members and guests)
builder.Services.AddScoped<IEventRegistrationService, EventRegistrationService>();

// officer features (each interface has one job; see Services/Interfaces)
builder.Services.AddScoped<IEventService, EventService>();
builder.Services.AddScoped<IAttendanceService, AttendanceService>();
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<IAccountApprovalService, AccountApprovalService>();
builder.Services.AddScoped<IIdScanService, IdScanService>();
builder.Services.AddSingleton<IIdImageStore, LocalIdImageStore>();
builder.Services.AddSingleton<IOcrReader, OcrReader>();   // singleton: the OCR model is loaded once and reused

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Login";
    });

var app = builder.Build();

// DEV ONLY: fill the database with the sample dataset (Data/SampleDataset.cs).
// Rows that already exist are skipped. All sample accounts use the password "Password123!".
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var seedDb = scope.ServiceProvider.GetRequiredService<SystemDbContext>();
    var hasher = new PasswordHasher<UserModel>();

    SampleDataset.Seed(seedDb);

    // accounts inserted by hand (e.g. SQL scripts) with the fake password "fake-hash"
    // get a real hash of "Password123!" so they can log in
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