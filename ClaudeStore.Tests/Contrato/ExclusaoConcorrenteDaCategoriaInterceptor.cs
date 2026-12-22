using ClaudeStore.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ClaudeStore.Tests.Contrato;

// Simula outro pedido que excluiu a mesma categoria depois da busca: o DELETE não afeta nenhuma linha e o EF lança
// DbUpdateConcurrencyException, só no SaveChanges que exclui a categoria. A categoria não é apagada de verdade.
public sealed class ExclusaoConcorrenteDaCategoriaInterceptor : SaveChangesInterceptor
{
    public const string TextoDaFalha = "conflito ficticio de concorrencia";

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
            throw new DbUpdateConcurrencyException(TextoDaFalha);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
