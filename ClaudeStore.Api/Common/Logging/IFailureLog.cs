namespace ClaudeStore.Api.Common.Logging;

// Registro de falha inesperada (ADR 0001): só identificadores numéricos e o erro completo mascarado.
public interface IFailureLog
{
    void Write(long categoryId, long userId, Exception exception);
}
