using EgitimPortali.Data;
using Microsoft.EntityFrameworkCore;
using EgitimPortali.Repositories;
using Microsoft.AspNetCore.Authentication.Cookies;
using EgitimPortali.Services;
using EgitimPortali.Models;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<ICourseRepository, CourseRepository>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IActivityLogService, ActivityLogService>();

builder.Services.AddScoped<ILessonRepository, LessonRepository>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

var app = builder.Build();

// Veritabanında düz metin kalmış şifreleri ilk açılışta otomatik Salt + PBKDF2 ile hash'le
using (var scope = app.Services.CreateScope())
{
    try
    {
        var userRepo = scope.ServiceProvider.GetRequiredService<IGenericRepository<AppUser>>();
        var users = await userRepo.GetAllAsync();
        foreach (var u in users)
        {
            if (!PasswordHelper.IsHashed(u.Password))
            {
                u.Password = PasswordHelper.HashPassword(u.Password);
                await userRepo.UpdateAsync(u);
            }
        }
    }
    catch
    {
        // Migration henüz uygulanmadıysa başlangıcı engelleme
    }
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

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
