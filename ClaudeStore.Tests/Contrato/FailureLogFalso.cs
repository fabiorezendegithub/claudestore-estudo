using ClaudeStore.Api.Common.Logging;

namespace ClaudeStore.Tests.Contrato;

// Substitui o registro de falha real e só conta as chamadas (cenário 41: bloqueio não gera registro).
public sealed class FailureLogFalso : IFailureLog
{
    private int _chamadas;

    public int Chamadas => Volatile.Read(ref _chamadas);

    public void Write(long categoryId, long userId, Exception exception)
        => Interlocked.Increment(ref _chamadas);
}
