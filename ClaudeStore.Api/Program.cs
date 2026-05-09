using ClaudeStore.Api.Data;
using ClaudeStore.Core.Models;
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
    "v1/transactions",
    (Request request, Handler handler) 
    => handler.Handle(request))
    .WithName("CreateTransaction")
    .WithSummary("Cria uma nova transação")
    .Produces<Response>();

app.MapPost(
    "v1/categories",
    (Request request, Handler handler)
    => handler.Handle(request))
    .WithName("Categories: Create")
    .WithSummary("Cria uma nova categoria")
    .Produces<Response>();

app.Run();


//REQUEST
public class Request
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

// RESPONSE
public class Response
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
}

//HANDLER
public class Handler(AppDbContext context)
{
    public Response Handle(Request request)
    {
        var category = new Category
        {
            Title = request.Title,
            Description = request.Description
        };  
        
        context.Categories.Add(category);
        context.SaveChanges();

        return new Response
        {
            Id = category.Id,
            Title = category.Title
        };
    }   
}