using System.Globalization;

namespace ClaudeStore.Api.Common.Logging;

// Grava o registro de falha pelo ILogger (destino atual: console da API; ver H7 no design).
// A exceção nunca é passada como objeto ao ILogger: só o erro completo (ToString, com exceções
// internas e rastreamento de pilha) já mascarado.
public class FailureLog(ILogger<FailureLog> logger, TimeProvider timeProvider) : IFailureLog
{
    private const string MessageTemplate =
        "Registro de falha. Data e hora (UTC): {OccurredAtUtc}; categoria: {CategoryId}; usuário: {UserId}; erro completo: {FullError}";

    public void Write(long categoryId, long userId, Exception exception)
    {
        var occurredAtUtc = timeProvider.GetUtcNow().UtcDateTime.ToString("O", CultureInfo.InvariantCulture);
        var fullError = EmailMask.Apply(exception.ToString());

        logger.LogError(MessageTemplate, occurredAtUtc, categoryId, userId, fullError);
    }
}
