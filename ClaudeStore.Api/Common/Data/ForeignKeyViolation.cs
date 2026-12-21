using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ClaudeStore.Api.Common.Data;

// Detecta a violação de chave estrangeira do PostgreSQL (SqlState 23503) em uma DbUpdateException.
// Rede de segurança da exclusão de categoria: se um lançamento surgir entre a checagem e o DELETE,
// a FK em RESTRICT barra a exclusão e o handler a trata como bloqueio, não como falha.
public static class ForeignKeyViolation
{
    public const string SqlState = PostgresErrorCodes.ForeignKeyViolation;

    public static bool IsForeignKeyViolation(DbUpdateException exception)
        => exception.InnerException is PostgresException { SqlState: SqlState };
}
