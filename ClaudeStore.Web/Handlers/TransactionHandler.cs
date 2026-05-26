using System.Net.Http.Json;
using ClaudeStore.Core.Common.Extensions;
using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Models;
using ClaudeStore.Core.Requests.Transactions;
using ClaudeStore.Core.Responses;

namespace ClaudeStore.Web.Handlers;

public class TransactionHandler(IHttpClientFactory httpClientFactory) : ITransactionHandler
{
    private readonly HttpClient _client = httpClientFactory.CreateClient(Configuration.HttpClientName);

    public async Task<Response<Transaction?>> CreateAsync(CreateTransactionRequest request)
    {
        var result = await _client.PostAsJsonAsync("v1/transactions", request);
        return await result.Content.ReadFromJsonAsync<Response<Transaction?>>()
               ?? new Response<Transaction?>(null, 400, "Falha ao criar transação");
    }

    public async Task<Response<Transaction?>> UpdateAsync(UpdateTransactionRequest request)
    {
        var result = await _client.PutAsJsonAsync($"v1/transactions/{request.Id}", request);
        return await result.Content.ReadFromJsonAsync<Response<Transaction?>>()
               ?? new Response<Transaction?>(null, 400, "Falha ao atualizar transação");
    }

    public async Task<Response<Transaction?>> DeleteAsync(DeleteTransactionRequest request)
    {
        var result = await _client.DeleteAsync($"v1/transactions/{request.Id}");
        return await result.Content.ReadFromJsonAsync<Response<Transaction?>>()
               ?? new Response<Transaction?>(null, 400, "Falha ao remover transação");
    }

    public async Task<Response<Transaction?>> GetByIdAsync(GetByIdTransactionRequest request)
    {
        return await _client.GetFromJsonAsync<Response<Transaction?>>($"v1/transactions/{request.Id}")
               ?? new Response<Transaction?>(null, 400, "Falha ao obter transação");
    }

    public async Task<PagedResponse<List<Transaction>>> GetByPeriodAsync(GetTransactionByPeriodRequest request)
    {
        const string format = "yyyy-MM-dd";
        
        var startDate = request.StartDate is not null
            ? request.StartDate.Value.ToString(format)
            : DateTime.UtcNow.GetFirstDay().ToString(format);
        
        var endDate = request.EndDate is not null
            ? request.EndDate.Value.ToString(format)
            : DateTime.UtcNow.GetLastDay().ToString(format);
        
        var url = $"v1/transactions?startDate={startDate}&endDate={endDate}";

        return await _client.GetFromJsonAsync<PagedResponse<List<Transaction>>>(url)
               ?? new PagedResponse<List<Transaction>>(null, 400, "Falha ao obter transações");
    }
}