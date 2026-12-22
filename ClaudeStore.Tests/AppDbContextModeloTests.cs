using ClaudeStore.Api.Data;
using ClaudeStore.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace ClaudeStore.Tests;

// Modelo do EF montado com o provider Npgsql, sem conectar a banco: a connection string é fictícia.
public class AppDbContextModeloTests
{
    private static AppDbContext CriarContextoSemBanco()
        => new(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=host-que-nao-existe.invalid;Database=x")
            .Options);

    [Fact]
    public void Modelo_ChaveEstrangeiraDoLancamentoParaCategoria_UsaRestrict()
    {
        using var context = CriarContextoSemBanco();
        var lancamento = context.Model.FindEntityType(typeof(Transaction));
        Assert.NotNull(lancamento);

        var chave = Assert.Single(
            lancamento.GetForeignKeys(),
            fk => fk.Properties.Any(p => p.Name == nameof(Transaction.CategoryId)));

        Assert.Equal(typeof(Category), chave.PrincipalEntityType.ClrType);
        Assert.Equal(DeleteBehavior.Restrict, chave.DeleteBehavior);
    }

    [Fact]
    public void Modelo_ComparadoComOSnapshotDasMigrations_NaoTemMudancaPendente()
    {
        using var context = CriarContextoSemBanco();

        // Compara o modelo com o AppDbContextModelSnapshot; não consulta o banco.
        Assert.False(
            context.Database.HasPendingModelChanges(),
            "O modelo mudou sem uma migration correspondente.");
    }
}
