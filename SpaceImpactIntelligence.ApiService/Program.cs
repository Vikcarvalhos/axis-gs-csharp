using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using SpaceImpactIntelligence.ApiService.Data;
using SpaceImpactIntelligence.ApiService.Interfaces;
using SpaceImpactIntelligence.ApiService.Middleware;
using SpaceImpactIntelligence.ApiService.Repositories;
using SpaceImpactIntelligence.ApiService.Services;
using SpaceImpactIntelligence.ApiService.Validation;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("spaceimpactdb");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 0))));

builder.Services.AddHealthChecks()
    .AddDbContextCheck<AppDbContext>(
        name: "database",
        tags: ["ready"]);

// Cookie authentication. The cookie expires 30 minutes after issuance,
// referencing AuthenticationService.CookieLifetime as the single source of truth.
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.ExpireTimeSpan = AuthenticationService.CookieLifetime;

        // This is an API: return 401/403 status codes instead of redirecting to login/access-denied pages.
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });

// Claims-based authorization policies.
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AuthenticatedUser", policy => policy.RequireAuthenticatedUser());
    options.AddPolicy("AdministratorOnly", policy => policy.RequireRole("Administrator"));
    options.AddPolicy("ResearcherOrAdministrator", policy => policy.RequireRole("Administrator", "Researcher"));
});

// Repositories. Scoped lifetime aligns with the scoped AppDbContext they depend on.
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<ITechnologyRepository, TechnologyRepository>();
builder.Services.AddScoped<IImpactCategoryRepository, ImpactCategoryRepository>();
builder.Services.AddScoped<IImpactRelationRepository, ImpactRelationRepository>();

// Services. Scoped because each depends on scoped repositories.
builder.Services.AddScoped<IStatisticsService, StatisticsService>();
builder.Services.AddScoped<IImpactAnalysisService, ImpactAnalysisService>();
builder.Services.AddScoped<IAuthenticationService, AuthenticationService>();

// Instance validators. Scoped because they depend on scoped repositories.
builder.Services.AddScoped<TechnologyValidator>();
builder.Services.AddScoped<UserValidator>();

var app = builder.Build();

// Centralized error-handling middleware.
// Registered early so it wraps the downstream pipeline (auth, controllers) and translates
// EF Core/MySQL provider exceptions into consistent HTTP responses without partial writes.
app.UseMiddleware<ErrorHandlingMiddleware>();

app.MapDefaultEndpoints();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
