using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Serialization;
using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Requests;
using ClaudeStore.Core.Requests.Account;
using ClaudeStore.Core.Responses;

namespace ClaudeStore.Web.Handlers;

file sealed class ProblemDetails
{
    [JsonPropertyName("errors")]
    public Dictionary<string, List<string>>? Errors { get; set; }
}

public class AccountHandler(IHttpClientFactory httpClientFactory) : IAccountHandler
{
    private readonly HttpClient _client = httpClientFactory.CreateClient(Configuration.HttpClientName);
    public async Task<Response<string>> LoginAsync(LoginRequest request)
    {
        var result = await _client.PostAsJsonAsync("v1/identity/login?useCookies=true", request);

        return result.IsSuccessStatusCode
            ? new Response<string>("Login realizado com sucesso!", 200, "Login realizado com sucesso!" )
            : new Response<string>(null, 400, "Falha ao realizar login!");
    }

    public async Task<Response<string>> RegisterAsync(RegisterRequest request)
    {
        var result = await _client.PostAsJsonAsync("v1/identity/register", request);

        if (result.IsSuccessStatusCode)
            return new Response<string>("Cadastro realizado com sucesso!", 201, "Cadastro realizado com sucesso!");

        var errors = new List<string>();

        try
        {
            var problem = await result.Content.ReadFromJsonAsync<ProblemDetails>();
            if (problem?.Errors is not null)
                errors.AddRange(problem.Errors.Values.SelectMany(v => v));
        }
        catch { }

        return new Response<string>(null, 400, "Não foi possível realizar o seu cadastro")
        {
            Errors = errors.Count > 0 ? errors : null
        };
    }

    public async Task LogoutAsync()
    {
        var emptyContent = new StringContent("{}", Encoding.UTF8, "application/json");
        await _client.PostAsJsonAsync("v1/identity/logout", emptyContent);
    }


}
