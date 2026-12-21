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

// Começou como teste de caracterização (tarefa 2.3 do D8); na tarefa 5.3 passou a fixar o novo comportamento (200, 409, 400 e 500).
// Limitação: IResult não expõe o status diretamente; o teste confere o tipo concreto de TypedResults
// (Ok<T> = 200, Conflict<T> = 409, BadRequest<T> = 400, JsonHttpResult<T> = 500) e sua propriedade StatusCode, sem executar o resultado num HttpContext.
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

    [Theory]
    [InlineData("42", 42)]
    [InlineData("abc", 0)]
    [InlineData(null, 0)]
    public async Task HandleAsync_ClaimNameIdentifier_PreencheUserNumericId(string? claim, long esperado)
    {
        var claims = new List<Claim> { new(ClaimTypes.Name, "a@b.com") };
        if (claim is not null) claims.Add(new Claim(ClaimTypes.NameIdentifier, claim));
        var usuario = new ClaimsPrincipal(new ClaimsIdentity(claims, "teste"));
        DeleteCategoryRequest? capturado = null;
        var handler = new Mock<ICategoryHandler>();
        handler.Setup(h => h.DeleteAsync(It.IsAny<DeleteCategoryRequest>()))
            .Callback<DeleteCategoryRequest>(r => capturado = r)
            .ReturnsAsync(new Response<Category?>(null, 200, "ok"));

        await DeleteCategoryEndpoint.HandleAsync(handler.Object, 1, usuario);

        Assert.NotNull(capturado);
        Assert.Equal(esperado, capturado!.UserNumericId);
        Assert.Equal("a@b.com", capturado.UserId);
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

    [Fact]
    public async Task HandleAsync_HandlerComBloqueio_Retorna409ComOResponseDoHandler()
    {
        var resposta = new Response<Category?>(null, 409, "bloqueio");
        var handler = CriarHandler(resposta);

        var result = await DeleteCategoryEndpoint.HandleAsync(handler.Object, 1, CriarUsuario("a@b.com"));

        var conflict = Assert.IsType<Conflict<Response<Category?>>>(result);
        Assert.Equal(409, conflict.StatusCode);
        Assert.Same(resposta, conflict.Value);
    }

    [Fact]
    public async Task HandleAsync_HandlerComCategoriaNaoEncontrada_Retorna400ComOResponseDoHandler()
    {
        var resposta = new Response<Category?>(null, 400, "Categoria não encontrada");
        var handler = CriarHandler(resposta);

        var result = await DeleteCategoryEndpoint.HandleAsync(handler.Object, 1, CriarUsuario("a@b.com"));

        var badRequest = Assert.IsType<BadRequest<Response<Category?>>>(result);
        Assert.Equal(400, badRequest.StatusCode);
        Assert.Same(resposta, badRequest.Value);
    }

    [Theory]
    [InlineData(500)]
    [InlineData(404)]
    [InlineData(201)]
    [InlineData(0)]
    public async Task HandleAsync_HandlerComFalhaOuCodigoInesperado_Retorna500ComOResponseDoHandler(int codigo)
    {
        var resposta = new Response<Category?>(null, codigo, "falha");
        var handler = CriarHandler(resposta);

        var result = await DeleteCategoryEndpoint.HandleAsync(handler.Object, 1, CriarUsuario("a@b.com"));

        var json = Assert.IsType<JsonHttpResult<Response<Category?>>>(result);
        Assert.Equal(500, json.StatusCode);
        Assert.Same(resposta, json.Value);
    }

    [Fact]
    public async Task HandleAsync_CategoriaInexistenteEDeOutroUsuario_RespondemIgual()
    {
        var inexistente = new Response<Category?>(null, 400, "Categoria não encontrada");
        var deOutroUsuario = new Response<Category?>(null, 400, "Categoria não encontrada");
        var handler = new Mock<ICategoryHandler>();
        handler.SetupSequence(h => h.DeleteAsync(It.IsAny<DeleteCategoryRequest>()))
            .ReturnsAsync(inexistente)
            .ReturnsAsync(deOutroUsuario);

        var r1 = Assert.IsType<BadRequest<Response<Category?>>>(
            await DeleteCategoryEndpoint.HandleAsync(handler.Object, 999, CriarUsuario("a@b.com")));
        var r2 = Assert.IsType<BadRequest<Response<Category?>>>(
            await DeleteCategoryEndpoint.HandleAsync(handler.Object, 5, CriarUsuario("a@b.com")));

        Assert.Equal(r1.StatusCode, r2.StatusCode);
        Assert.Equal(r1.Value!.Code, r2.Value!.Code);
        Assert.Equal(r1.Value.Message, r2.Value.Message);
        Assert.Equal(r1.Value.Errors, r2.Value.Errors);
    }

    [Fact]
    public async Task HandleAsync_RespostaDeFalha_RepassaSemAcrescentarDetalheTecnico()
    {
        var resposta = new Response<Category?>(null, 500, "Não foi possível remover a categoria");
        var handler = CriarHandler(resposta);

        var result = await DeleteCategoryEndpoint.HandleAsync(handler.Object, 1, CriarUsuario("a@b.com"));

        var json = Assert.IsType<JsonHttpResult<Response<Category?>>>(result);
        Assert.Equal("Não foi possível remover a categoria", json.Value!.Message);
        Assert.Null(json.Value.Errors);
        Assert.Null(json.Value.Data);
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
