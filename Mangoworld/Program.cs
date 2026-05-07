using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using MangoWorld.Data;

var builder = WebApplication.CreateBuilder(args);

// =====================================================
// CONEXIÓN A SQL SERVER - Windows Auth (igual que Presupuestos)
// =====================================================
builder.Services.AddDbContext<MangoWorldContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// =====================================================
// MVC con Vistas Razor (igual que Presupuestos)
// =====================================================
builder.Services.AddControllersWithViews();

// =====================================================
// AUTENTICACIÓN CON COOKIE para el panel de admin
// Los clientes NO necesitan iniciar sesión
// =====================================================
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Admin/Login";
        options.LogoutPath = "/Admin/Logout";
        options.AccessDeniedPath = "/Admin/Login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Cookie.Name = "MangoWorld.Admin";
    });

builder.Services.AddAuthorization();

var app = builder.Build();

// =====================================================
// PIPELINE
// =====================================================
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
