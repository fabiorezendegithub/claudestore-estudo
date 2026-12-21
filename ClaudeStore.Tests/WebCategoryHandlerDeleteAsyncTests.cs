using System.Net;
using System.Text;
using System.Text.Json;
using ClaudeStore.Core.Requests.Categories;
using ClaudeStore.Web.Handlers;
using Moq;

namespace ClaudeStore.Tests;

// Começou como teste de caracterização (tarefa 2.5 do D8); na tarefa 6.1 passou a fixar o novo comportamento:
// Response só para 200, 409, 400 e 500; exceção nos demais casos (decisões B1 e D1).
// Sessão expirada (verificação 1.5): a API responde 302 para uma página de login que dá 404 sem corpo, ou a
// chamada falha na rede/CORS; no Web isso chega como status inesperado (404) ou como exceção de comunicação.
public class WebCategoryHandlerDeleteAsyncTests
{
    private sealed class FakeHttpMessageHandler(
        HttpStatusCode status, string? body, string contentType = "application/json", Exception? falha = null)
        : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            if (falha is not null) throw falha;
            var response = new HttpResponseMessage(status)
            {
                Content = new StringContent(body ?? string.Empty, Encoding.UTF8, contentType)
            };
            return Task.FromResult(response);
        }
    }

    private static (CategoryHandler Handler, FakeHttpMessageHandler Fake) CriarHandler(
        HttpStatusCode status, string? body, string contentType = "application/json", Exception? falha = null)
    {
        var fake = new FakeHttpMessageHandler(status, body, contentType, falha);
        var client = new HttpClient(fake) { BaseAddress = new Uri("http://localhost/") };
        var factory = new Mock<IHttpClientFactory>();
        factory.Setup(f => f.CreateClient(It.IsAny<string>())).Returns(client);
        return (new CategoryHandler(factory.Object), fake);
    }

    private static DeleteCategoryRequest Pedido(long id = 1) => new() { Id = id };

    [Fact]
    public async Task DeleteAsync_ComRequisicaoValida_EnviaDeleteParaRotaDaCategoria()
    {
        var (handler, fake) = CriarHandler(HttpStatusCode.OK, """{"data":null,"message":"ok"}""");

        await handler.DeleteAsync(Pedido(7));

        Assert.Equal(HttpMethod.Delete, fake.LastRequest!.Method);
        Assert.Equal("/v1/categories/7", fake.LastRequest.RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task DeleteAsync_Status200_DevolveCode200EMensagemDoCorpo()
    {
        var (handler, _) = CriarHandler(HttpStatusCode.OK,
            """{"data":{"id":1,"title":"Mercado"},"message":"Categoria removida com sucesso","code":200}""");

        var result = await handler.DeleteAsync(Pedido());

        Assert.Equal(200, result.Code);
        Assert.True(result.IsSuccess);
        Assert.Equal("Categoria removida com sucesso", result.Message);
        Assert.NotNull(result.Data);
    }

    [Theory]
    [InlineData(HttpStatusCode.Conflict, 409, "bloqueio")]
    [InlineData(HttpStatusCode.BadRequest, 400, "Categoria não encontrada")]
    [InlineData(HttpStatusCode.InternalServerError, 500, "falha")]
    public async Task DeleteAsync_Status409400Ou500_DevolveCodeDoStatusEMensagemDoCorpo(
        HttpStatusCode status, int codigo, string mensagem)
    {
        // o code do corpo (200) é ignorado: vale o status HTTP
        var (handler, _) = CriarHandler(status, $$"""{"data":null,"message":"{{mensagem}}","code":200}""");

        var result = await handler.DeleteAsync(Pedido());

        Assert.Equal(codigo, result.Code);
        Assert.False(result.IsSuccess);
        Assert.Equal(mensagem, result.Message);
        Assert.Null(result.Data);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.NoContent)]
    [InlineData(HttpStatusCode.Redirect)]
    public async Task DeleteAsync_StatusInesperado_LancaHttpRequestException(HttpStatusCode status)
    {
        var (handler, _) = CriarHandler(status, """{"data":null,"message":"x"}""");

        var excecao = await Assert.ThrowsAsync<HttpRequestException>(() => handler.DeleteAsync(Pedido()));

        Assert.Equal(status, excecao.StatusCode);
    }

    [Fact]
    public async Task DeleteAsync_SessaoExpirada404SemCorpo_LancaHttpRequestException()
    {
        // caso encontrado na 1.5: o redirecionamento para o login termina em 404 com corpo vazio
        var (handler, _) = CriarHandler(HttpStatusCode.NotFound, string.Empty);

        await Assert.ThrowsAsync<HttpRequestException>(() => handler.DeleteAsync(Pedido()));
    }

    [Fact]
    public async Task DeleteAsync_Status200ComCorpoHtml_LancaExcecao()
    {
        // redirecionamento de sessão expirada que acaba numa página HTML com 200
        var (handler, _) = CriarHandler(HttpStatusCode.OK, "<html><body>Login</body></html>", "text/html");

        await Assert.ThrowsAnyAsync<Exception>(() => handler.DeleteAsync(Pedido()));
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Conflict)]
    public async Task DeleteAsync_ComCorpoVazio_LancaJsonException(HttpStatusCode status)
    {
        var (handler, _) = CriarHandler(status, string.Empty);

        await Assert.ThrowsAsync<JsonException>(() => handler.DeleteAsync(Pedido()));
    }

    [Fact]
    public async Task DeleteAsync_ComCorpoIlegivel_LancaJsonException()
    {
        var (handler, _) = CriarHandler(HttpStatusCode.InternalServerError, "{isso não é json");

        await Assert.ThrowsAsync<JsonException>(() => handler.DeleteAsync(Pedido()));
    }

    [Fact]
    public async Task DeleteAsync_ComCorpoJsonNull_LancaInvalidOperationException()
    {
        var (handler, _) = CriarHandler(HttpStatusCode.OK, "null");

        await Assert.ThrowsAsync<InvalidOperationException>(() => handler.DeleteAsync(Pedido()));
    }

    [Fact]
    public async Task DeleteAsync_FalhaDeComunicacao_PropagaAExcecao()
    {
        var (handler, _) = CriarHandler(HttpStatusCode.OK, null, falha: new HttpRequestException("sem rede"));

        await Assert.ThrowsAsync<HttpRequestException>(() => handler.DeleteAsync(Pedido()));
    }

    [Fact]
    public async Task DeleteAsync_TempoEsgotado_PropagaTaskCanceledException()
    {
        var (handler, _) = CriarHandler(HttpStatusCode.OK, null, falha: new TaskCanceledException("tempo esgotado"));

        await Assert.ThrowsAsync<TaskCanceledException>(() => handler.DeleteAsync(Pedido()));
    }
}
