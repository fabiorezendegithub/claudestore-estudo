using ClaudeStore.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace ClaudeStore.Tests.Contrato;

// Simula a FK em RESTRICT barrando o DELETE da categoria (SqlState 23503) só no SaveChanges que a exclui,
// como se um lançamento tivesse surgido depois da checagem prévia. Usado no cenário 12.
public sealed class ViolacaoDeChaveEstrangeiraAoExcluirCategoriaInterceptor : SaveChangesInterceptor
{
    public const string TextoDoBanco = "violacao ficticia de chave estrangeira";

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        var excluiCategoria = eventData.Context?
            .ChangeTracker
            .Entries<Category>()
            .Any(e => e.State == EntityState.Deleted) ?? false;

        if (excluiCategoria)
            throw new DbUpdateException(
                "Erro fictício ao salvar",
                new PostgresException(TextoDoBanco, "ERROR", "ERROR", "23503"));

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
