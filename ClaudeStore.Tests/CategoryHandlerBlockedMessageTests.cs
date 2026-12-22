using ClaudeStore.Api.Handlers;

namespace ClaudeStore.Tests;

// Montagem da mensagem de bloqueio: singular, plural sem separador de milhar e sem número
// quando a quantidade não foi confirmada (ausente ou 0).
public class CategoryHandlerBlockedMessageTests
{
    [Theory]
    [InlineData(null, "Não é possível excluir a categoria Mercado: ela possui lançamentos. Exclua ou mova os lançamentos antes.")]
    [InlineData(0, "Não é possível excluir a categoria Mercado: ela possui lançamentos. Exclua ou mova os lançamentos antes.")]
    [InlineData(1, "Não é possível excluir a categoria Mercado: ela possui 1 lançamento. Exclua ou mova o lançamento antes.")]
    [InlineData(2, "Não é possível excluir a categoria Mercado: ela possui 2 lançamentos. Exclua ou mova os lançamentos antes.")]
    [InlineData(1000, "Não é possível excluir a categoria Mercado: ela possui 1000 lançamentos. Exclua ou mova os lançamentos antes.")]
    public void BlockedMessage_ConformeAQuantidade_RetornaOTextoExato(int? quantidade, string esperada)
        => Assert.Equal(esperada, CategoryHandler.BlockedMessage("Mercado", quantidade));
}
