using System.Net;
using System.Text;
using System.Text.Json;
using ClaudeStore.Core.Requests.Categories;
using ClaudeStore.Web.Handlers;
using Moq;

namespace ClaudeStore.Tests;

// Teste de caracterização: fixa o comportamento atual (tarefa 2.5 do D8); será alterado quando a mudança for implementada
public class WebCategoryHandlerDeleteAsyncTests
{
    private sealed class FakeHttpMessageHandler(HttpStatusCode status, string? body) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            var response = new HttpResponseMessage(status)
            {
                Content = new StringContent(body ?? string.Empty, Encoding.UTF8, "application/json")
            };
            return Task.FromResult(response);
        }
    }

    private static (CategoryHandler Handler, FakeHttpMessageHandler Fake) CriarHandler(
        HttpStatusCode status, string? body)
    {
        var fake = new FakeHttpMessageHandler(status, body);
        var client = new HttpClient(fake) { BaseAddress = new Uri("http://localhost/") };
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(client);
        return (new CategoryHandler(factory.Object), fake);
    }

    [Fact]
    public async Task DeleteAsync_ComRequisicaoValida_EnviaDeleteParaRotaDaCategoria()
    {
        var (handler, fake) = CriarHandler(HttpStatusCode.OK, """{"data":null,"message":"ok"}""");

        await handler.DeleteAsync(new DeleteCategoryRequest { Id = 7 });

        Assert.Equal(HttpMethod.Delete, fake.LastRequest!.Method);
        Assert.Equal("/v1/categories/7", fake.LastRequest.RequestUri!.AbsolutePath);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task DeleteAsync_ComCorpoJsonEmQualquerStatus_DevolveCode200ELeOCorpo(HttpStatusCode status)
    {
        var (handler, _) = CriarHandler(status, """{"data":null,"message":"mensagem do corpo","code":400}""");

        var result = await handler.DeleteAsync(new DeleteCategoryRequest { Id = 1 });

        // Code não tem setter e é ignorado na desserialização: fica o padrão (200), mesmo com status 400/500
        Assert.Equal(200, result.Code);
        Assert.True(result.IsSuccess);
        Assert.Equal("mensagem do corpo", result.Message);
    }

    [Fact]
    public async Task DeleteAsync_ComCorpoJsonNull_DevolveResponseComCodigo400()
    {
        var (handler, _) = CriarHandler(HttpStatusCode.OK, "null");

        var result = await handler.DeleteAsync(new DeleteCategoryRequest { Id = 1 });

        Assert.Equal(400, result.Code);
        Assert.False(result.IsSuccess);
        Assert.Equal("Falha ao remover categoria", result.Message);
    }

    [Fact]
    public async Task DeleteAsync_ComCorpoVazio_LancaJsonException()
    {
        // não verificado: usuário confere ao rodar (esperado: JsonException, pois não há token JSON)
        var (handler, _) = CriarHandler(HttpStatusCode.NoContent, string.Empty);

        await Assert.ThrowsAsync<JsonException>(
            () => handler.DeleteAsync(new DeleteCategoryRequest { Id = 1 }));
    }
}
