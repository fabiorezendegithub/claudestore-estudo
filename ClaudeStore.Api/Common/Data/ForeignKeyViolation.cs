using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ClaudeStore.Api.Common.Data;

// Detecta a violação de chave estrangeira do PostgreSQL em uma DbUpdateException: SqlState 23503
// (foreign_key_violation) ou 23001 (restrict_violation, usado a partir do PostgreSQL 18 para ON DELETE RESTRICT).
// Rede de segurança da exclusão de categoria: se um lançamento surgir entre a checagem e o DELETE,
// a FK em RESTRICT barra a exclusão e o handler a trata como bloqueio, não como falha.
public static class ForeignKeyViolation
{
    public static bool IsForeignKeyViolation(DbUpdateException exception)
        => exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.RestrictViolation
        };
}
