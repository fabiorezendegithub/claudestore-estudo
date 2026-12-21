using ClaudeStore.Api;
using ClaudeStore.Api.Common.Api;
using ClaudeStore.Api.Data;
using ClaudeStore.Api.Endpoints;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddConfiguration();
builder.AddSecurity();
builder.AddDataContexts();
builder.AddCrossOrigin();
builder.AddDocumentation();
builder.AddServices();

var app = builder.Build();

for (var attempt = 1; ; attempt++)
{
    try
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (db.Database.IsRelational())
            await db.Database.MigrateAsync();
        break;
    }
    catch (Exception ex) when (attempt < 30)
    {
        app.Logger.LogWarning(
            ex,
            "Banco de dados indisponível. Tentando novamente em 2 segundos. Tentativa {Attempt}/30.",
            attempt);
        await Task.Delay(TimeSpan.FromSeconds(2));
    }
}

if(app.Environment.IsDevelopment())
    app.ConfigureDevEnvironment();

app.UseCors(ApiConfiguration.CorsPolicyName);
app.UseSecurity();
app.UseDocumentation();
app.MapEndpoints();

app.Run();
