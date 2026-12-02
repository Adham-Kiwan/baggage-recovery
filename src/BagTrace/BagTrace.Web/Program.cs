using System.Text.Json;
using BaggageRecovery.Contracts.Events.Diagnostics;
using BaggageRecovery.Contracts.Events.FromSkyBook;
using BaggageRecovery.Messaging;
using BagTrace.Web.Data;
using BagTrace.Web.Hubs;
using BagTrace.Web.Messaging.Handlers;
using BagTrace.Web.Models;
using BagTrace.Web.Repositories;
using BagTrace.Web.Security;
using BagTrace.Web.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;

QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);

// ---- Logging: console + daily rolling file (logs/bagtrace-YYYYMMDD.log) ----
builder.Host.UseSerilog((context, logger) => logger
    .ReadFrom.Configuration(context.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File("logs/bagtrace-.log", rollingInterval: RollingInterval.Day));

// ---- Database (BagTraceDb, owned by BagTrace only) ----
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddScoped<StaffCaseUpdates>();
builder.Services.AddScoped<IStaffCaseUpdates>(services => services.GetRequiredService<StaffCaseUpdates>());
builder.Services.AddDbContext<ApplicationDbContext>((services, options) => options.UseSqlServer(connectionString)
    .AddInterceptors(services.GetRequiredService<StaffCaseUpdates>()));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// ---- Identity with roles ----
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequiredLength = 8;
        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager<StaffSignInManager>();

var dataProtection = builder.Services.AddDataProtection().SetApplicationName("BagTrace");
if (builder.Configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Events.OnValidatePrincipal = async context =>
    {
        // Check the current stamp and activation flag on every authenticated request.
        var signIn = context.HttpContext.RequestServices.GetRequiredService<SignInManager<ApplicationUser>>();
        if (await signIn.ValidateSecurityStampAsync(context.Principal) is not { IsActive: true })
        {
            context.RejectPrincipal();
            await signIn.SignOutAsync();
        }
    };
});

builder.Services.AddRazorPages(options =>
{
    foreach (var page in new[] { "/Account/Register", "/Account/RegisterConfirmation" })
        options.Conventions.AddAreaPageRouteModelConvention("Identity", page, model => model.Selectors.Clear());
});

builder.Services.AddControllersWithViews();
builder.Services.AddSignalR();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped(typeof(IRepository<>), typeof(Repository<>));
builder.Services.AddScoped<IFoundBagRepository, FoundBagRepository>();
builder.Services.AddScoped<IFoundBagService, FoundBagService>();
builder.Services.AddScoped<IBagPhotoStorage, LocalBagPhotoStorage>();
builder.Services.AddScoped<IStaffAccountService, StaffAccountService>();
builder.Services.AddScoped<IManifestRepository, ManifestRepository>();
builder.Services.AddScoped<IManifestService, ManifestService>();
builder.Services.AddScoped<IReportRepository, ReportRepository>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IReportExport, ReportExport>();
builder.Services.AddScoped<ICaseRepository, CaseRepository>();
builder.Services.AddScoped<ICaseIntake, CaseIntake>();
builder.Services.AddScoped<ICaseService, CaseService>();
builder.Services.AddScoped<ICaseRecoveryRepository, CaseRecoveryRepository>();
builder.Services.AddScoped<ICaseRecoveryService, CaseRecoveryService>();
builder.Services.AddScoped<IMatchingService, MatchingService>();
builder.Services.Configure<GeminiOptions>(builder.Configuration.GetSection("Gemini"));
builder.Services.AddHttpClient<IBagImageAnalyzer, GeminiBagImageAnalyzer>(http =>
{
    http.BaseAddress = new Uri("https://generativelanguage.googleapis.com/");
    http.MaxResponseContentBufferSize = 64 * 1024;
})
.RedactLoggedHeaders(static _ => true)
.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });

// ---- RabbitMQ messaging: outbox publisher + inbox consumer (BackgroundServices) ----
builder.Services.AddRabbitMqMessaging<ApplicationDbContext>(builder.Configuration)
    .AddHandler<PingRequested, PingRequestedHandler>()
    .AddHandler<BagCheckedIn, BagCheckedInHandler>()
    .AddHandler<LostBagReported, LostBagReportedHandler>()
    .AddHandler<LostBagReportUpdated, LostBagReportUpdatedHandler>()
    .AddHandler<LostBagReportCancelled, LostBagReportCancelledHandler>()
    .AddHandler<VerificationAnswered, VerificationAnsweredHandler>()
    .AddHandler<DeliveryPaymentCompleted, DeliveryPaymentCompletedHandler>()
    .AddHandler<CollectionMethodChosen, CollectionMethodChosenHandler>()
    .AddHandler<DeliveryReceiptConfirmed, DeliveryReceiptConfirmedHandler>()
    .AddHandler<DeliveryProblemReported, DeliveryProblemReportedHandler>();

// ---- Health checks: database + RabbitMQ (rabbitmq check is added by AddRabbitMqMessaging) ----
builder.Services.AddHealthChecks().AddDbContextCheck<ApplicationDbContext>("database");

var app = builder.Build();

await DbInitializer.InitializeAsync(app.Services, app.Environment.IsDevelopment());

if (app.Environment.IsDevelopment())
{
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

app.MapHub<StaffHub>(StaffHub.Path, options => options.CloseOnAuthenticationExpiration = true);

app.Run();
