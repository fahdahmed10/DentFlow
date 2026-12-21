using App.Data;
using App.Services;
using App.Services.Calendar;
using DotNetEnv;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;


var builder = WebApplication.CreateBuilder(args);

Env.Load(Path.Combine(builder.Environment.ContentRootPath, ".env"));

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<ApplicationDbContext>();
builder.Services.AddScoped<IPhotoStorage, PhotoStorage>(); //this means one photo storages is created per web request
builder.Services.AddScoped<IPatientAccess, PatientAccess>();
builder.Services.AddScoped<DocumentStorage>(); // private medical files (member 5)
builder.Services.AddCalendarSync(); // Google Calendar sync for appointments; off when GOOGLE_* settings are empty
builder.Services.AddScoped<AppointmentService>(); // appointment rules (double-booking, status changes) and calendar sync

// Cookie authentication: AccountController signs users in/out; [Authorize] sends anonymous users to LoginPath.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
    options.SlidingExpiration = true;
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.Name = ".DentalClinic.Auth";
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;

    // One small database query per authenticated request is accepted for this project; static files are served before authentication.
    options.Events.OnValidatePrincipal = AuthCookieEvents.ValidateAsync;
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// MapStaticAssets() below only knows files that existed at build time. Photos are uploaded while
// the app is running, so UseStaticFiles() is needed for them to be served (and to survive a refresh).
app.UseStaticFiles();

app.UseRouting();
app.UseAuthentication();

app.Use(async (context, next) =>
{
    context.Response.OnStarting(() =>
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            context.Response.Headers.CacheControl = "no-store";
            context.Response.Headers.Pragma = "no-cache";
        }

        return Task.CompletedTask;
    });

    await next();
});

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

using (var scope = app.Services.CreateScope())
{
    try
    {
        await UserSeeder.SeedAsync(scope.ServiceProvider);
    }
    catch (Exception exception)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogError(exception, "User seeding failed.");
    }
}

app.Run();
