using ClaudeStore.Api.Common.Logging;
using ClaudeStore.Api.Data;
using ClaudeStore.Api.Handlers;
using ClaudeStore.Core.Requests.Categories;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace ClaudeStore.Tests;

// Verificação da tarefa 5.4 (D8): sem Docker, um AppDbContext com UseNpgsql apontando para um host
// que não existe faz o DeleteAsync cair no catch geral (falha inesperada).
public class CategoryHandlerDeleteAsyncBancoInalcancavelTests
{
    private static AppDbContext CriarContextoSemBanco()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=host-que-nao-existe.invalid;Database=x;Username=x;Password=x;Timeout=3;Pooling=false")
            .Options;
        return new AppDbContext(options);
    }

    [Fact]
    public async Task DeleteAsync_BancoInalcancavel_Retorna500ComTextoFixoERegistraFalhaUmaVez()
    {
        await using var context = CriarContextoSemBanco();
        var failureLog = new Mock<IFailureLog>();
        var handler = new CategoryHandler(context, failureLog.Object);
        var request = new DeleteCategoryRequest { Id = 7, UserId = "dono@exemplo.com", UserNumericId = 42 };

        var response = await handler.DeleteAsync(request);

        Assert.Equal(500, response.Code);
        Assert.Equal("Não foi possível remover a categoria", response.Message);
        Assert.Null(response.Errors);
        Assert.Null(response.Data);
        failureLog.Verify(l => l.Write(7, 42, It.IsAny<Exception>()), Times.Once);
        failureLog.VerifyNoOtherCalls();
    }
}
