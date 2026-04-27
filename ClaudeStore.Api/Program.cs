var builder = WebApplication.CreateBuilder(args);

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


app.Run();


//REQUEST
public class Request
{
    public string Title { get; set; } = string.Empty;
    public int Type { get; set; }
    public decimal Among { get; set; }
    public long CategoryId {get; set; }
    public string UserId { get; set; } = string.Empty;
}

// RESPONSE
public class Response
{
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
}

//HANDLER
public class Handler
{
    public Response Handle(Request request)
    {
        // Lógica para criar uma nova transação
        // Persiste no banco
        return new Response
        {
            Id = 4,
            Title = request.Title
        };
    }   
}