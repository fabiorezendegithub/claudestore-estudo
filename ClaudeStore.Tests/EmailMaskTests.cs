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
}
