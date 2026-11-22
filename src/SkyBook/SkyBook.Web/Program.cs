using System.Text.Json;
using BaggageRecovery.Contracts.Events.Diagnostics;
using BaggageRecovery.Contracts.Events.FromBagTrace;
using BaggageRecovery.Messaging;
using SkyBook.Web.Data;
using SkyBook.Web.Hubs;
using SkyBook.Web.Messaging.Handlers;
using SkyBook.Web.Models;
using SkyBook.Web.Repositories;
using SkyBook.Web.Services;
using SkyBook.Web.Services.Identity;
using SkyBook.Web.Services.Payments;
using SkyBook.Web.Services.Realtime;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// ---- Logging: console + daily rolling file (logs/skybook-YYYYMMDD.log) ----
builder.Host.UseSerilog((context, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/skybook-.log", rollingInterval: RollingInterval.Day));

// ---- Database (SkyBookDb, owned by SkyBook only) ----
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
// AfterCommitInterceptor is scoped (one per request / consumed message): it runs queued SignalR pushes only after
// the transaction commits (SB-13). The (sp, options) overload resolves it from the same scope as the DbContext.
builder.Services.AddScoped<AfterCommitInterceptor>();
builder.Services.AddScoped<IAfterCommitActions>(sp => sp.GetRequiredService<AfterCommitInterceptor>());
builder.Services.AddDbContext<ApplicationDbContext>((sp, options) => options
    .UseSqlServer(connectionString)
    .AddInterceptors(sp.GetRequiredService<AfterCommitInterceptor>()));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// ---- Identity with roles ----
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequiredLength = 8;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>(); // puts FullName in the cookie (after AddRoles, which replaces the factory)

// ---- Data protection (SH-12): the keys that encrypt the login cookie and antiforgery tokens ----
// By default a container keeps them inside itself, so every rebuild invents new keys and logs everyone out.
// When DataProtection:KeysPath is set (Docker: a named volume at /keys), the keys are saved there and survive rebuilds.
// Not set (local dotnet run): ASP.NET Core's default per-user key ring is used, which already survives restarts.
var dataProtection = builder.Services.AddDataProtection().SetApplicationName("SkyBook");
if (builder.Configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));

builder.Services.AddControllersWithViews();
builder.Services.AddSignalR(); // PassengerHub: live report updates (SB-13)

// ---- App layers (all scoped = one instance per HTTP request, sharing the request's DbContext) ----
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IFlightRepository, FlightRepository>();
builder.Services.AddScoped<IBookingRepository, BookingRepository>();
builder.Services.AddScoped<IFlightService, FlightService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<ILostBagReportRepository, LostBagReportRepository>();
builder.Services.AddScoped<ILostBagReportService, LostBagReportService>();
builder.Services.AddScoped<IVerificationService, VerificationService>();
builder.Services.AddScoped<IDeliveryService, DeliveryService>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IFakePayGateway, FakePayGateway>();
builder.Services.AddScoped<IPassengerNotifier, PassengerNotifier>();
builder.Services.AddScoped<INotificationRepository, NotificationRepository>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IAdminOverviewRepository, AdminOverviewRepository>();
builder.Services.AddScoped<IAdminOverviewService, AdminOverviewService>();

// ---- RabbitMQ messaging: outbox publisher + inbox consumer (BackgroundServices) ----
builder.Services.AddRabbitMqMessaging<ApplicationDbContext>(builder.Configuration)
    .AddHandler<PongReplied, PongRepliedHandler>()
    .AddHandler<LostReportStatusChanged, LostReportStatusChangedHandler>()
    .AddHandler<VerificationRequested, VerificationRequestedHandler>()
    .AddHandler<DeliveryQuoteIssued, DeliveryQuoteIssuedHandler>()
    .AddHandler<DeliveryStatusChanged, DeliveryStatusChangedHandler>()
    .AddHandler<LostReportClosed, LostReportClosedHandler>();

// ---- Health checks: database + RabbitMQ (rabbitmq check is added by AddRabbitMqMessaging) ----
builder.Services.AddHealthChecks().AddDbContextCheck<ApplicationDbContext>("database");

var app = builder.Build();

await DbInitializer.InitializeAsync(app.Services);

// SB-20: friendly error pages in EVERY environment (the demo runs as Development in Docker too). The exception handler
// logs the exception and re-executes /Home/Error; status codes without a body (404 from NotFound(), 403, 400 from the
// antiforgery check) re-execute /Home/StatusCodePage. Set "Errors:ShowDeveloperPage": true to see stack traces while debugging.
if (app.Environment.IsDevelopment() && app.Configuration.GetValue("Errors:ShowDeveloperPage", false))
{
    app.UseDeveloperExceptionPage();
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseStatusCodePagesWithReExecute("/Home/StatusCodePage", "?code={0}");

app.UseSerilogRequestLogging();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new { name = e.Key, status = e.Value.Status.ToString(), description = e.Value.Description })
        }));
    }
});

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.MapHub<PassengerHub>(PassengerHub.Path);

app.Run();
