using System.Security.Claims;
using ClaudeStore.Api.Common.Api;
using ClaudeStore.Api.Data;
using ClaudeStore.Api.Endpoints;
using ClaudeStore.Api.Handlers;
using ClaudeStore.Api.Models;
using ClaudeStore.Core;
using ClaudeStore.Core.Handlers;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.AddConfiguration();
builder.AddDocumentation();
builder.AddSecurity();
builder.AddDataContext();
builder.AddServices();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi();
app.UseSwagger();
app.UseSwaggerUI();

app.MapEndpoints();

app.MapGroup("v1/Identity")
    .WithTags("Identity")
    .MapIdentityApi<User>();

app.MapGroup("v1/Identity")
    .WithTags("Identity")
    .MapPost("/logout", async (SignInManager<User> signInManager) =>
{
    await signInManager.SignOutAsync();
    return Results.Ok();
})
.RequireAuthorization();

app.MapGroup("v1/Identity")
    .WithTags("Identity")
    .MapGet("/roles", async (ClaimsPrincipal user) =>
    {
        if(user.Identity?.IsAuthenticated != true)
            return Results.Unauthorized();

        var identity = (ClaimsIdentity)user.Identity;
        var roles = identity
        .FindAll(identity.RoleClaimType)
        .Select(c => new
        {
            c.Issuer,
            c.OriginalIssuer,
            c.Type,
            c.Value,
            c.ValueType
        }).ToList();

        return TypedResults.Json(roles);
    })
.RequireAuthorization();

app.Run();


