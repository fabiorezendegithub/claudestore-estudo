using System.Security.Claims;
using ClaudeStore.Api.Endpoints.Categories;
using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Models;
using ClaudeStore.Core.Requests.Categories;
using ClaudeStore.Core.Responses;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;

namespace ClaudeStore.Tests;

// Teste de caracterização: fixa o comportamento atual (tarefa 2.3 do D8); será alterado quando a mudança for implementada.
// Limitação: IResult não expõe o status diretamente; o teste confere o tipo concreto de TypedResults
// (Ok<T> = 200, BadRequest<T> = 400) e sua propriedade StatusCode, sem executar o resultado num HttpContext.
public class DeleteCategoryEndpointTests
{
    private static ClaimsPrincipal CriarUsuario(string? nome)
    {
        var identity = nome is null
            ? new ClaimsIdentity()
            : new ClaimsIdentity([new Claim(ClaimTypes.Name, nome)], "teste");
        return new ClaimsPrincipal(identity);
    }

    private static Mock<ICategoryHandler> CriarHandler(Response<Category?> resposta)
    {
        var handler = new Mock<ICategoryHandler>();
        handler.Setup(h => h.DeleteAsync(It.IsAny<DeleteCategoryRequest>()))
            .ReturnsAsync(resposta);
        return handler;
    }

    [Fact]
    public async Task HandleAsync_HandlerComSucesso_Retorna200ComOResponseDoHandler()
    {
        var resposta = new Response<Category?>(null, 200, "Categoria excluída");
        var handler = CriarHandler(resposta);

        var result = await DeleteCategoryEndpoint.HandleAsync(handler.Object, 1, CriarUsuario("a@b.com"));

        var ok = Assert.IsType<Ok<Response<Category?>>>(result);
        Assert.Equal(200, ok.StatusCode);
        Assert.Same(resposta, ok.Value);
    }

    [Theory]
    [InlineData(404)]
    [InlineData(500)]
    public async Task HandleAsync_HandlerComFalha_Retorna400ComOResponseDoHandler(int codigo)
    {
        var resposta = new Response<Category?>(null, codigo, "falha");
        var handler = CriarHandler(resposta);

        var result = await DeleteCategoryEndpoint.HandleAsync(handler.Object, 1, CriarUsuario("a@b.com"));

        var badRequest = Assert.IsType<BadRequest<Response<Category?>>>(result);
        Assert.Equal(400, badRequest.StatusCode);
        Assert.Same(resposta, badRequest.Value);
        Assert.Equal(codigo, badRequest.Value!.Code);
    }

    [Fact]
    public async Task HandleAsync_UsuarioComName_PreencheUserIdComIdentityName()
    {
        DeleteCategoryRequest? capturado = null;
        var handler = new Mock<ICategoryHandler>();
        handler.Setup(h => h.DeleteAsync(It.IsAny<DeleteCategoryRequest>()))
            .Callback<DeleteCategoryRequest>(r => capturado = r)
            .ReturnsAsync(new Response<Category?>(null));

        await DeleteCategoryEndpoint.HandleAsync(handler.Object, 42, CriarUsuario("dono@exemplo.com"));

        Assert.NotNull(capturado);
        Assert.Equal("dono@exemplo.com", capturado!.UserId);
        Assert.Equal(42, capturado.Id);
    }

    [Fact]
    public async Task HandleAsync_UsuarioSemName_PreencheUserIdComTextoVazio()
    {
        DeleteCategoryRequest? capturado = null;
        var handler = new Mock<ICategoryHandler>();
        handler.Setup(h => h.DeleteAsync(It.IsAny<DeleteCategoryRequest>()))
            .Callback<DeleteCategoryRequest>(r => capturado = r)
            .ReturnsAsync(new Response<Category?>(null));

        await DeleteCategoryEndpoint.HandleAsync(handler.Object, 1, CriarUsuario(null));

        Assert.NotNull(capturado);
        Assert.Equal(string.Empty, capturado!.UserId);
    }
}
