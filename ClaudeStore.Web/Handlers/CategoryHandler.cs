using System.Net.Http.Json;
using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Models;
using ClaudeStore.Core.Requests.Categories;
using ClaudeStore.Core.Responses;

namespace ClaudeStore.Web.Handlers;

public class CategoryHandler(IHttpClientFactory httpClientFactory) : ICategoryHandler
{
    private readonly HttpClient _client = httpClientFactory.CreateClient(Configuration.HttpClientName);

    public async Task<Response<Category?>> CreateAsync(CreateCategoryRequest request)
    {
        var result = await _client.PostAsJsonAsync("v1/categories", request);

        return await result.Content.ReadFromJsonAsync<Response<Category?>>()
               ?? new Response<Category?>(null, 400, "Falha ao criar categoria");
    }

    public async Task<Response<Category?>> UpdateAsync(UpdateCategoryRequest request)
    {
        var result = await _client.PutAsJsonAsync($"v1/categories/{request.Id}", request);
        return await result.Content.ReadFromJsonAsync<Response<Category?>>()
               ?? new Response<Category?>(null, 400, "Falha ao atualizar categoria");
    }

    public async Task<Response<Category?>> DeleteAsync(DeleteCategoryRequest request)
    {
        var result = await _client.DeleteAsync($"v1/categories/{request.Id}");

        // Só a exclusão usa o status HTTP real (decisão B1): 200, 409, 400 e 500 viram Response;
        // qualquer outro status (401, 404, 302 seguido etc.) é resposta inesperada e vira exceção,
        // que a tela trata com a mensagem genérica de comunicação.
        var status = (int)result.StatusCode;
        if (status is not (200 or 409 or 400 or 500))
            throw new HttpRequestException(
                $"Resposta inesperada ao excluir a categoria: {status}", null, result.StatusCode);

        // Corpo ilegível, vazio ou que não é JSON (ex.: HTML de redirecionamento) lança exceção.
        var body = await result.Content.ReadFromJsonAsync<Response<Category?>>()
                   ?? throw new InvalidOperationException("Resposta da exclusão sem corpo.");

        // O Code do corpo é ignorado (não tem setter na desserialização); vale o status HTTP.
        return new Response<Category?>(status == 200 ? body.Data : null, status, body.Message);
    }

    public async Task<Response<Category?>> GetByIdAsync(GetByIdCategoryRequest request)
        => await _client.GetFromJsonAsync<Response<Category?>>($"v1/categories/{request.Id}")
           ?? new Response<Category?>(null, 400, "Falha ao obter categoria");


    public async Task<PagedResponse<List<Category>>> GetAllAsync(GetAllCategoriesRequest request)
        => await _client.GetFromJsonAsync<PagedResponse<List<Category>>>(
               $"v1/categories?pageNumber={request.PageNumber}&pageSize={request.PageSize}")
           ?? new PagedResponse<List<Category>>(null, 400, "Falha ao obter categorias");
}