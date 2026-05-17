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

        Configuration.ConnectionString = 
            builder
            .Configuration
            .GetConnectionString("DefaultConnection") 
            ?? string.Empty;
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
        builder.Services.AddAuthorization();
    }

    public static void AddDataContexts(
        this WebApplicationBuilder builder)
    {
        builder.Services.AddDbContext<AppDbContext>(options =>
            options.UseSqlServer(Configuration.ConnectionString));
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
    }
}
