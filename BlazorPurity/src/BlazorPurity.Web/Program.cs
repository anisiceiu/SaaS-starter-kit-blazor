using BlazorPurity.Application.Admin.Interfaces;
using BlazorPurity.Application.Auditing.Interfaces;
using BlazorPurity.Application.Billing;
using BlazorPurity.Application.Billing.Interfaces;
using BlazorPurity.Infrastructure.Admin;
using BlazorPurity.Infrastructure.Auditing;
using BlazorPurity.Infrastructure.Billing;
using BlazorPurity.Infrastructure.Billing.Paddle;
using BlazorPurity.Infrastructure.Identity;
using BlazorPurity.Web.Authentication;
using BlazorPurity.Web.Components;
using BlazorPurity.Web.Endpoints;
using BlazorPurity.Web.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using System.Net;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme)
    .AddIdentityCookies();

builder.Services.AddAntiforgery();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireActiveSubscription", policy =>
    {
        policy.RequireAuthenticatedUser();

        policy.AddRequirements(
            new ActiveSubscriptionRequirement());
    });
});

builder.Services.AddCascadingAuthenticationState();

builder.Services.AddPurityIdentity(builder.Configuration);

builder.Services.Configure<PaddleOptions>(
    builder.Configuration.GetSection("Paddle"));

builder.Services.AddScoped<
    IIdentityEmailSender,
    DevelopmentEmailSender>();
builder.Services.AddScoped<IAdminUserService, AdminUserService>();
builder.Services.AddScoped<IAdminRoleService, AdminRoleService>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();

builder.Services.AddScoped<IBillingPlanService, BillingPlanService>();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CustomAntiforgeryStateProvider>();
builder.Services.AddScoped(sp =>
    new HttpClient
    {
        BaseAddress = new Uri(
            sp.GetRequiredService<NavigationManager>().BaseUri)
    });


builder.Services.AddHttpClient<IPaddleCheckoutService, PaddleCheckoutService>(
    (serviceProvider, client) =>
    {
        var options = serviceProvider
            .GetRequiredService<IOptions<PaddleOptions>>()
            .Value;

        client.BaseAddress = new Uri(
            options.ApiBaseUrl.TrimEnd('/') + "/");

        client.Timeout = TimeSpan.FromSeconds(30);
    });

builder.Services
    .AddOptions<PaddleOptions>()
    .Bind(builder.Configuration.GetSection(PaddleOptions.SectionName))
    .Validate(
        options =>
            options.Environment.Equals(
                "Sandbox",
                StringComparison.OrdinalIgnoreCase)
            ||
            options.Environment.Equals(
                "Production",
                StringComparison.OrdinalIgnoreCase),
        "Paddle environment must be Sandbox or Production.")
    .Validate(
        options =>
            options.Environment.Equals(
                "Sandbox",
                StringComparison.OrdinalIgnoreCase)
                ? options.ApiBaseUrl.StartsWith(
                    "https://sandbox-api.paddle.com",
                    StringComparison.OrdinalIgnoreCase)
                : options.ApiBaseUrl.StartsWith(
                    "https://api.paddle.com",
                    StringComparison.OrdinalIgnoreCase),
        "Paddle API URL does not match the selected environment.")
    .ValidateOnStart();

builder.Services.AddSingleton<PaddleWebhookSignatureValidator>();
builder.Services.AddScoped<IPaddleWebhookService, PaddleWebhookService>();

builder.Services.AddScoped<IBillingService, BillingService>();

builder.Services.AddScoped<
    ISubscriptionAccessService,
    SubscriptionAccessService>();

builder.Services.AddScoped<
    IAuthorizationHandler,
    ActiveSubscriptionHandler>();

builder.Services.AddHttpClient<
    IPaddleCustomerPortalService,
    PaddleCustomerPortalService>();

var app = builder.Build();


using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    await IdentitySeeder.SeedAsync(services);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

// Prevent caching of Blazor pages to prevent showing cached authenticated content after logout
app.Use(async (context, next) =>
{
    // Skip API and static assets - they should be cacheable
    if (!context.Request.Path.StartsWithSegments("/api") &&
        !context.Request.Path.StartsWithSegments("/assets") &&
        !context.Request.Path.StartsWithSegments("/lib") &&
        !context.Request.Path.StartsWithSegments("/_blazor") &&
        !context.Request.Path.StartsWithSegments("/app.css") &&
        context.Request.Path != "/" || context.Request.Path.StartsWithSegments("/authentication"))
    {
        // For Blazor interactive pages (authenticated or not), disable caching
        // This is critical to prevent showing cached authenticated content after logout
        context.Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate, max-age=0, private";
        context.Response.Headers["Pragma"] = "no-cache";
        context.Response.Headers["Expires"] = "0";
    }

    await next();
});

app.UseAuthentication();

app.UseAuthorization();

app.UseAntiforgery();

app.MapPaddleWebhookEndpoints();



app.MapPaidSampleEndpoints();
app.MapPurityAuthenticationEndpoints();
app.MapBillingEndpoints();


app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();
//.RequireAuthorization();



app.Run();
