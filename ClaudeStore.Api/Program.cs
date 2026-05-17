using ClaudeStore.Api.Common.Api;
using ClaudeStore.Api.Endpoints;
using ClaudeStore.Api.Models;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

builder.AddConfiguration();
builder.AddSecurity();
builder.AddDataContexts();
//builder.AddCrossOrigin();
builder.AddDocumentation();
builder.AddServices();

var app = builder.Build();

if(app.Environment.IsDevelopment())
    app.ConfigureDevEnvironment();

//app.UseCors("AllowAll");
app.UseSecurity();
app.UseDocumentation();
app.MapEndpoints();

app.Run();
