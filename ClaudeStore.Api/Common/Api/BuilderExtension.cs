using ClaudeStore.Api.Common.Logging;
using ClaudeStore.Api.Data;
using ClaudeStore.Api.Handlers;
using ClaudeStore.Api.Models;
using ClaudeStore.Core;
using ClaudeStore.Core.Handlers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ClaudeStore.Api.Common.Api;

public static class BuilderExtension
{
    public static void AddConfiguration(
        this WebApplicationBuilder builder)
    {
        Configuration.ConnectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? string.Empty;
        Configuration.BackendUrl = builder.Configuration.GetValue<string>("BackendUrl") ?? string.Empty;
        Configuration.FrontendUrl = builder.Configuration.GetValue<string>("FrontendUrl") ?? string.Empty;
    }

    public static void AddDocumentation(
        this WebApplicationBuilder builder)
    {
        builder.Services.AddOpenApi();
        builder.Services.AddSwaggerGen();
    }

    public static void AddSecurity(
        this WebApplicationBuilder builder)
    {
        builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        builder.Services.ConfigureApplicationCookie(options =>
        {
            if (!builder.Environment.IsProduction())
                return;

            options.Cookie.SameSite = SameSiteMode.None;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        });
        builder.Services.AddAuthorization();
    }

    public static void AddDataContexts(
        this WebApplicationBuilder builder)
    {
        if (string.IsNullOrWhiteSpace(Configuration.ConnectionString))
            throw new InvalidOperationException(
                "Configure ConnectionStrings:DefaultConnection with a PostgreSQL/Supabase connection string.");

        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(Configuration.ConnectionString));
    }

    public static void AddCrossOrigin(this WebApplicationBuilder builder)
    {
        builder.Services.AddCors(
            options => options.AddPolicy(
                ApiConfiguration.CorsPolicyName,
                policy => policy
                    .WithOrigins(Configuration.BackendUrl, Configuration.FrontendUrl)
                    .AllowAnyMethod()
                    .AllowAnyHeader()
                    .AllowCredentials()
            ));
    }

    public static void AddServices(
        this WebApplicationBuilder builder)
    {
        builder.Services.AddIdentityCore<User>()
            .AddRoles<IdentityRole<long>>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddApiEndpoints(); 
        builder.Services.AddTransient<ICategoryHandler, CategoryHandler>();
        builder.Services.AddTransient<ITransactionHandler, TransactionHandler>();
        builder.Services.AddTransient<IReportHandler, ReportHandler>();
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddTransient<IFailureLog, FailureLog>();
    }
}
