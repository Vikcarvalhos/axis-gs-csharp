using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Authorization;
using SpaceImpactIntelligence.Web.ApiClients;

var builder = WebApplication.CreateBuilder(args);

// Aspire shared defaults: service discovery, resilience-configured HttpClients,
// telemetry, and health checks. ConfigureHttpClientDefaults wires service discovery +
// standard resilience into every HttpClient, so the logical "https://apiservice" name resolves.
builder.AddServiceDefaults();

// The Web maintains its OWN cookie session (separate from the API). After the API
// validates credentials, the AccountController signs the user in here with the role
// claim. LoginPath makes unauthenticated requests to protected pages return a 302
// redirect to /Account/Login rather than a 401.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/Login";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
        options.SlidingExpiration = false;
    });

// A global authorization filter requires an authenticated user for EVERY controller/
// action by default; the AccountController's Login/Logout opt out via [AllowAnonymous].
// Combined with the cookie LoginPath above, unauthenticated users are
// redirected to Login without rendering protected content.
builder.Services.AddControllersWithViews(options =>
{
    var policy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
    options.Filters.Add(new AuthorizeFilter(policy));
});

// Needed by CookieForwardingHandler to read the incoming request's cookies.
builder.Services.AddHttpContextAccessor();

// DelegatingHandler that forwards the current user's session cookie to the API.
builder.Services.AddTransient<CookieForwardingHandler>();

// Typed API clients registered against the discovered ApiService endpoint, each with
// cookie forwarding so server-side calls carry the authenticated session.
var apiBaseAddress = new Uri("https://apiservice");

builder.Services.AddHttpClient<TechnologyApiClient>(client => client.BaseAddress = apiBaseAddress)
    .AddHttpMessageHandler<CookieForwardingHandler>();

builder.Services.AddHttpClient<CategoryApiClient>(client => client.BaseAddress = apiBaseAddress)
    .AddHttpMessageHandler<CookieForwardingHandler>();

builder.Services.AddHttpClient<UserApiClient>(client => client.BaseAddress = apiBaseAddress)
    .AddHttpMessageHandler<CookieForwardingHandler>();

builder.Services.AddHttpClient<StatisticsApiClient>(client => client.BaseAddress = apiBaseAddress)
    .AddHttpMessageHandler<CookieForwardingHandler>();

builder.Services.AddHttpClient<AuthApiClient>(client => client.BaseAddress = apiBaseAddress)
    .AddHttpMessageHandler<CookieForwardingHandler>();

var app = builder.Build();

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

// Aspire default endpoints (health checks, etc.).
app.MapDefaultEndpoints();

app.Run();
