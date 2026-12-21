// File: Program.cs
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PassSlot.Data;
using PassSlot.Models;
using PassSlot.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((val, field) => "Giá trị nhập vào không hợp lệ.");
    options.ModelBindingMessageProvider.SetValueIsInvalidAccessor(val => "Giá trị nhập vào không hợp lệ.");
    options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(field => "Vui lòng chỉ nhập số hợp lệ.");
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(val => "Vui lòng nhập đầy đủ thông tin.");
    options.ModelBindingMessageProvider.SetMissingBindRequiredValueAccessor(field => "Vui lòng nhập đầy đủ thông tin.");
    options.ModelBindingMessageProvider.SetMissingKeyOrValueAccessor(() => "Vui lòng nhập đầy đủ thông tin.");
    options.ModelBindingMessageProvider.SetNonPropertyAttemptedValueIsInvalidAccessor(val => "Giá trị nhập vào không hợp lệ.");
    options.ModelBindingMessageProvider.SetNonPropertyValueMustBeANumberAccessor(() => "Vui lòng chỉ nhập số hợp lệ.");
    options.ModelBindingMessageProvider.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Giá trị nhập vào không hợp lệ.");
    options.ModelBindingMessageProvider.SetUnknownValueIsInvalidAccessor(field => "Giá trị nhập vào không hợp lệ.");
});

// 1. Kết nối tới SQL Server (LAPTOP-1ADCQU9B\SQLEXPRESS)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? @"Server=LAPTOP-1ADCQU9B\SQLEXPRESS;Database=PassSlotDB;Trusted_Connection=True;TrustServerCertificate=True;";

builder.Services.AddDbContext<PassSlotDbContext>(options =>
    options.UseSqlServer(connectionString));

// Ánh xạ DbContext cho SlotBookingController
builder.Services.AddScoped<DbContext>(sp => sp.GetRequiredService<PassSlotDbContext>());

// 2. Cấu hình Cookie Authentication & Authorization
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
    });

// 3. Đăng ký Services Nghiệp vụ & Cryptographic Password Hasher
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<DynamicPricingAndBoundaryService>();
builder.Services.AddScoped<CourtScheduleService>();

var app = builder.Build();

app.UseStaticFiles();
app.UseRouting();

// Middleware Authentication & Authorization
app.UseAuthentication();
app.UseAuthorization();

// Tự động Seed dữ liệu khi khởi động
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PassSlotDbContext>();
    var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
    try
    {
        PassSlotDbContext.SeedThaiNguyenVenues(db);
        PassSlotDbContext.SeedUsersAndOwnership(db, hasher);
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogWarning(ex, "Lỗi khi chạy Seed dữ liệu tự động lúc khởi động.");
    }
}

app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
