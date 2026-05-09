using ClaudeStore.Api.Data;
using ClaudeStore.Core.Models;
using ClaudeStore.Core.Requests.Categories;
using ClaudeStore.Core.Responses;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? string.Empty;

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddTransient<Handler>();

builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.MapOpenApi();
app.UseSwagger();
app.UseSwaggerUI();

app.MapGet("/", () => "Hello World!");

app.MapPost(
    "v1/categories",
    (CreateCategoryRequest request, Handler handler)
    => handler.Handle(request))
    .WithName("Categories: Create")
    .WithSummary("Cria uma nova categoria")
    .Produces<Response<Category>>();

app.Run();


//HANDLER
public class Handler(AppDbContext context)
{
    public Response<Category> Handle(CreateCategoryRequest request)
    {
        var category = new Category
        {
            Title = request.Title,
            Description = request.Description
        };  
        
        context.Categories.Add(category);
        context.SaveChanges();

        return new Response<Category>
        {            
            Data = category,
        };
    }   
}