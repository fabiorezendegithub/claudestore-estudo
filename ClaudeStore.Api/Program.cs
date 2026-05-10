using ClaudeStore.Api.Data;
using ClaudeStore.Api.Handlers;
using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Models;
using ClaudeStore.Core.Requests.Categories;
using ClaudeStore.Core.Responses;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? string.Empty;

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddTransient<ICategoryHandler, CategoryHandler>();

builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.MapOpenApi();
app.UseSwagger();
app.UseSwaggerUI();

app.MapPost(
    "v1/categories",
    async (CreateCategoryRequest request, ICategoryHandler handler) =>
    {
        var response = await handler.CreateAsync(request);
        return Results.StatusCode(response.Code);
    })
    .WithName("Categories: Create")
    .WithSummary("Cria uma nova categoria")
    .Produces<Response<Category>>();

app.MapPut("v1/categories/{id:long}",
    async (long id,
           UpdateCategoryRequest request,
           ICategoryHandler handler)
    =>
    {
        request.Id = id;
        var response = await handler.UpdateAsync(request);
        return Results.StatusCode(response.Code);
    })
    .WithName("Categories: Update")
    .WithSummary("Atualiza uma categoria existente")
    .Produces<Response<Category?>>();

app.MapDelete("v1/categories/{id:long}",
    async (long id,
          ICategoryHandler handler)
          =>
    {
        var request = new DeleteCategoryRequest() { Id = id, UserId = "teste" };
        return await handler.DeleteAsync(request);
    })
    .WithName("Categories: Delete")
    .WithSummary("Exclui uma categoria existente")
    .Produces<Response<Category?>>();

app.MapGet("v1/categories/{id:long}",
    async (long id, ICategoryHandler handler)
    =>
    {
    var request = new GetByIdCategoryRequest() { Id = id, UserId = "teste" };
        return await handler.GetByIdAsync(request);
    })
    .WithName("Categories: GetById")
    .WithSummary("Obtém uma categoria por ID")
    .Produces<Response<Category?>>();

app.MapGet("v1/categories",
    async (ICategoryHandler handler)
    =>
    {
        var request = new GetAllCategoriesRequest() { UserId = "teste" };
        return await handler.GetAllAsync(request);
    })
    .WithName("Categories: GetAll")
    .WithSummary("Obtém uma lista paginada de categorias")
    .Produces<PagedResponse<List<Category>>>();


app.Run();


