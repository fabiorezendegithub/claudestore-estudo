using ClaudeStore.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;

namespace ClaudeStore.Tests.Contrato;

// Simula a FK em RESTRICT barrando o DELETE da categoria (SqlState 23503) só no SaveChanges que a exclui,
// como se um lançamento tivesse surgido depois da checagem prévia. Usado no cenário 12.
// A ação recebe o contexto do pedido e roda logo antes da recusa: é onde o teste registra o lançamento da corrida.
public sealed class ViolacaoDeChaveEstrangeiraAoExcluirCategoriaInterceptor(Func<DbContext, Task> antesDaViolacao) : SaveChangesInterceptor
{
    public const string TextoDoBanco = "violacao ficticia de chave estrangeira";

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        var excluiCategoria = eventData.Context?
            .ChangeTracker
            .Entries<Category>()
            .Any(e => e.State == EntityState.Deleted) ?? false;

        if (excluiCategoria)
        {
            await antesDaViolacao(eventData.Context!);

            throw new DbUpdateException(
                "Erro fictício ao salvar",
                new PostgresException(TextoDoBanco, "ERROR", "ERROR", "23503"));
        }

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
