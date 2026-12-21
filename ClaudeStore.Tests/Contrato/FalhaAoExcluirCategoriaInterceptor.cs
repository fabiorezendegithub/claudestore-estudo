using ClaudeStore.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ClaudeStore.Tests.Contrato;

// Simula o banco recusando a conexão só no SaveChanges que exclui uma categoria
// (cadastro, login e semeadura continuam funcionando). Usado no cenário 37.
public sealed class FalhaAoExcluirCategoriaInterceptor : SaveChangesInterceptor
{
    public const string TextoDaFalha = "Connection refused";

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
            throw new InvalidOperationException(TextoDaFalha);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
