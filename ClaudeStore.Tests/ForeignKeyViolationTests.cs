using ClaudeStore.Api.Common.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace ClaudeStore.Tests;

public class ForeignKeyViolationTests
{
    private static PostgresException CriarPostgresException(string sqlState)
        => new("erro de teste", "ERROR", "ERROR", sqlState);

    [Fact]
    public void IsForeignKeyViolation_InnerExceptionComSqlState23503_RetornaVerdadeiro()
    {
        var exception = new DbUpdateException("falha", CriarPostgresException("23503"));

        Assert.True(ForeignKeyViolation.IsForeignKeyViolation(exception));
    }

    [Fact]
    public void IsForeignKeyViolation_InnerExceptionComSqlState23001_RetornaVerdadeiro()
    {
        // PostgreSQL 18: a FK em RESTRICT passa a responder restrict_violation.
        var exception = new DbUpdateException("falha", CriarPostgresException("23001"));

        Assert.True(ForeignKeyViolation.IsForeignKeyViolation(exception));
    }

    [Theory]
    [InlineData("23505")]
    [InlineData("57P01")]
    public void IsForeignKeyViolation_InnerExceptionComOutroSqlState_RetornaFalso(string sqlState)
    {
        var exception = new DbUpdateException("falha", CriarPostgresException(sqlState));

        Assert.False(ForeignKeyViolation.IsForeignKeyViolation(exception));
    }

    [Fact]
    public void IsForeignKeyViolation_InnerExceptionQueNaoEPostgres_RetornaFalso()
    {
        var exception = new DbUpdateException("falha", new InvalidOperationException("outra"));

        Assert.False(ForeignKeyViolation.IsForeignKeyViolation(exception));
    }

    [Fact]
    public void IsForeignKeyViolation_SemInnerException_RetornaFalso()
    {
        var exception = new DbUpdateException("falha");

        Assert.False(ForeignKeyViolation.IsForeignKeyViolation(exception));
    }
}
