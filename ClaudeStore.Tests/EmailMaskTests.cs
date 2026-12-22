using System.Diagnostics;
using ClaudeStore.Api.Common.Logging;

namespace ClaudeStore.Tests;

// Tarefa 3.1 do D8: máscara de e-mail do erro completo (requisito "Registro de falha sem dados pessoais").
public class EmailMaskTests
{
    [Fact]
    public void Apply_TextoComUmEmail_SubstituiOEmailPorAsteriscos()
    {
        var resultado = EmailMask.Apply("Falha ao consultar dados de ana@exemplo.com: Connection refused");

        Assert.Equal("Falha ao consultar dados de ***: Connection refused", resultado);
        Assert.DoesNotContain("ana@exemplo.com", resultado);
    }

    [Fact]
    public void Apply_TextoComVariosEmails_SubstituiCadaEmailPorAsteriscos()
    {
        var resultado = EmailMask.Apply("Conflito entre ana@exemplo.com e bia@exemplo.com");

        Assert.Equal("Conflito entre *** e ***", resultado);
        Assert.DoesNotContain("ana@exemplo.com", resultado);
        Assert.DoesNotContain("bia@exemplo.com", resultado);
    }

    [Fact]
    public void Apply_TextoSemEmail_DevolveOTextoSemAlteracao()
    {
        const string texto = "Connection refused";

        var resultado = EmailMask.Apply(texto);

        Assert.Equal(texto, resultado);
        Assert.DoesNotContain("***", resultado);
    }

    [Fact]
    public void Apply_TextoComNomeEValor_MantemONomeEOValor()
    {
        const string texto = "Falha em Mercado, valor 50,00";

        var resultado = EmailMask.Apply(texto);

        Assert.Equal(texto, resultado);
    }

    [Fact]
    public void Apply_EmailEmVariasLinhas_SubstituiEmTodasAsLinhas()
    {
        var texto = $"Primeira ana@exemplo.com{Environment.NewLine}   at Metodo(){Environment.NewLine}Segunda bia@exemplo.com.";

        var resultado = EmailMask.Apply(texto);

        Assert.Equal($"Primeira ***{Environment.NewLine}   at Metodo(){Environment.NewLine}Segunda ***.", resultado);
    }

    [Theory]
    [InlineData("ana@intranet")]
    [InlineData("ana@açaí.com.br")]
    [InlineData("joão@exemplo.com")]
    [InlineData("joa\u0303o@exemplo.com")]
    [InlineData("ana@ac\u0327ai\u0301.com.br")]
    [InlineData("d'avila@exemplo.com")]
    [InlineData("d’avila@exemplo.com")]
    [InlineData("ana!#$%&'*+-/=?^_`{|}~silva@exemplo.com")]
    [InlineData("\"ana silva\"@exemplo.com")]
    [InlineData("ana@[192.168.0.1]")]
    public void Apply_EmailForaDoFormatoAsciiComum_SubstituiOEnderecoInteiro(string email)
    {
        var resultado = EmailMask.Apply($"Falha ao consultar {email}: Connection refused");

        Assert.Equal("Falha ao consultar ***: Connection refused", resultado);
    }

    [Theory]
    [InlineData("Key (Email)=('a@b.com') already exists.", "Key (Email)=('***') already exists.")]
    [InlineData("Key (Email)=(d'avila@intranet) already exists.", "Key (Email)=(***) already exists.")]
    [InlineData("WHERE u.Email='a@b.com'", "WHERE u.Email='***'")]
    [InlineData("\"a@b.com\", <c@d>, mailto:e@f.com.", "\"***\", <***>, mailto:***.")]
    [InlineData("Failed to connect to user@host:5432", "Failed to connect to ***:5432")]
    public void Apply_EmailCercadoPorPontuacao_MantemOTextoAoRedor(string texto, string esperado)
    {
        var resultado = EmailMask.Apply(texto);

        Assert.Equal(esperado, resultado);
    }

    [Theory]
    [InlineData("SELECT c.\"Id\" FROM \"Category\" AS c WHERE c.\"Id\" = @__id_0 AND c.\"UserId\"=@p0")]
    [InlineData("Parameters=[@__id_0='5', @p0='?'], VALUES (@p0, @p1)")]
    [InlineData("Operadores @ , @> , <@ e @@ sem endereço")]
    [InlineData("   at Npgsql.NpgsqlCommand.<ExecuteReader>d__1.MoveNext() in C:\\src\\@tipos\\Command.cs:line 10")]
    public void Apply_ArrobaSemEndereco_DevolveOTextoSemAlteracao(string texto)
    {
        var resultado = EmailMask.Apply(texto);

        Assert.Equal(texto, resultado);
    }

    [Theory]
    [InlineData("a@b=c@d", "***=***")]
    [InlineData("a@b.com='c@d'", "***='***'")]
    [InlineData("\"a\"@b\\\"c\"@d", "***\\***")]
    [InlineData("\"a\\\"b\"@c.com", "***")]
    [InlineData("\\\"a b\"@x.com", "\\***")]
    public void Apply_EnderecosColadosOuComAspasEscapadas_SubstituiTodos(string texto, string esperado)
    {
        var resultado = EmailMask.Apply(texto);

        Assert.Equal(esperado, resultado);
    }

    [Fact]
    public void Apply_ParteLocalEntreAspasComMaisDe64Caracteres_SubstituiOEnderecoInteiro()
    {
        var email = $"\"{string.Concat(Enumerable.Repeat("nome ", 20))}\"@exemplo.com";

        var resultado = EmailMask.Apply(email);

        Assert.Equal("***", resultado);
    }

    // Protege contra a volta do custo quadrático. O limite é folgado de propósito: a expressão atual leva
    // milissegundos nestes textos e a anterior levava dezenas de segundos.
    [Theory]
    [InlineData("a")]
    [InlineData("\\\"")]
    [InlineData("a=")]
    [InlineData("a'")]
    [InlineData("\"\\\r\\")]
    public void Apply_TextoLongoRepetitivo_MascaraOEmailFinalSemCustoQuadratico(string trecho)
    {
        const int tamanho = 200_000;
        var texto = string.Concat(Enumerable.Repeat(trecho, tamanho / trecho.Length));

        var relogio = Stopwatch.StartNew();
        var resultado = EmailMask.Apply($"{texto} ana@exemplo.com");
        relogio.Stop();

        Assert.True(resultado == $"{texto} ***", "O e-mail no fim do texto longo não foi mascarado como esperado.");
        Assert.True(relogio.Elapsed < TimeSpan.FromSeconds(5), $"A máscara levou {relogio.Elapsed}.");
    }
}
