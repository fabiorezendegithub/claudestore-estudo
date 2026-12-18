using ClaudeStore.Api.Common.Logging;
using Microsoft.Extensions.Logging;
using Moq;

namespace ClaudeStore.Tests;

// Tarefas 3.2a e 3.2b do D8: implementação do registro de falha (requisitos "Registro de falha da exclusão"
// e "Registro de falha sem dados pessoais"). O ILogger é simulado com Moq; os campos são lidos do estado
// estruturado passado a ILogger.Log (Arguments[2]) e a exceção, do argumento Arguments[3].
public class FailureLogTests
{
    private static readonly DateTimeOffset UtcFixo = new(2026, 12, 10, 14, 32, 0, TimeSpan.Zero);
    private static readonly string[] CamposProprios = ["OccurredAtUtc", "CategoryId", "UserId"];

    private sealed record Registro(
        LogLevel Nivel,
        IReadOnlyDictionary<string, object?> Campos,
        object? ExcecaoPassada,
        string MensagemFormatada);

    private static Exception CriarFalha(string mensagemExterna, string mensagemInterna)
    {
        try
        {
            try
            {
                LancarFalhaInterna(mensagemInterna);
                return null!;
            }
            catch (Exception interna)
            {
                throw new InvalidOperationException(mensagemExterna, interna);
            }
        }
        catch (Exception externa)
        {
            return externa;
        }
    }

    private static void LancarFalhaInterna(string mensagem) => throw new TimeoutException(mensagem);

    private static Registro Registrar(long categoryId, long userId, Exception exception, TimeProvider? relogio = null)
    {
        var logger = new Mock<ILogger<FailureLog>>();
        var failureLog = new FailureLog(logger.Object, relogio ?? new FixedTimeProvider(UtcFixo));

        failureLog.Write(categoryId, userId, exception);

        var chamada = Assert.Single(logger.Invocations, i => i.Method.Name == nameof(ILogger.Log));
        var estado = Assert.IsAssignableFrom<IReadOnlyList<KeyValuePair<string, object?>>>(chamada.Arguments[2]);
        var formatador = Assert.IsAssignableFrom<Delegate>(chamada.Arguments[4]);
        var mensagem = Assert.IsType<string>(formatador.DynamicInvoke(estado, null));

        return new Registro(
            Assert.IsType<LogLevel>(chamada.Arguments[0]),
            estado.ToDictionary(c => c.Key, c => c.Value),
            chamada.Arguments[3],
            mensagem);
    }

    private static string ErroCompleto(Registro registro) => Assert.IsType<string>(registro.Campos["FullError"]);

    [Fact]
    public void Write_FalhaInesperada_RegistraNivelErrorComDataUtcCategoriaUsuarioEErroCompleto()
    {
        var falha = CriarFalha("Erro ao executar o comando no banco.", "Connection refused");

        var registro = Registrar(5, 42, falha);

        Assert.Equal(LogLevel.Error, registro.Nivel);
        Assert.Equal("2026-12-10T14:32:00.0000000Z", registro.Campos["OccurredAtUtc"]);
        Assert.Equal(5L, registro.Campos["CategoryId"]);
        Assert.Equal(42L, registro.Campos["UserId"]);
        Assert.Contains("Connection refused", ErroCompleto(registro));
    }

    [Fact]
    public void Write_RelogioComHorarioLocalDeBrasilia_RegistraADataEHoraEmUtc()
    {
        var horarioLocal = new DateTimeOffset(2026, 12, 10, 11, 32, 0, TimeSpan.FromHours(-3));
        var falha = CriarFalha("Erro ao executar o comando no banco.", "Connection refused");

        var registro = Registrar(5, 42, falha, new FixedTimeProvider(horarioLocal));

        var dataHora = Assert.IsType<string>(registro.Campos["OccurredAtUtc"]);
        Assert.Equal("2026-12-10T14:32:00.0000000Z", dataHora);
        Assert.DoesNotContain("11:32", dataHora);
    }

    [Fact]
    public void Write_ExcecaoComInternaEPilha_RegistraErroCompletoIgualAoToStringDaExcecao()
    {
        var falha = CriarFalha("Erro ao executar o comando no banco.", "Connection refused");

        var registro = Registrar(5, 42, falha);

        var erro = ErroCompleto(registro);
        Assert.Equal(falha.ToString(), erro);
        Assert.Contains("Erro ao executar o comando no banco.", erro);
        Assert.Contains("---> System.TimeoutException: Connection refused", erro);
        Assert.Contains(nameof(LancarFalhaInterna), erro);
        Assert.Contains(nameof(CriarFalha), erro);
    }

    [Fact]
    public void Write_QualquerFalha_TemSomenteOsCamposPropriosEOErroCompleto()
    {
        var falha = CriarFalha("Erro ao executar o comando no banco.", "Connection refused");

        var registro = Registrar(5, 42, falha);

        var campos = registro.Campos.Keys.Where(k => k != "{OriginalFormat}").OrderBy(k => k).ToArray();
        Assert.Equal(new[] { "CategoryId", "FullError", "OccurredAtUtc", "UserId" }, campos);
    }

    [Fact]
    public void Write_UsuarioComEmail_IdentificaOUsuarioSomentePeloIdentificadorNumerico()
    {
        var falha = CriarFalha("Erro ao executar o comando no banco.", "Connection refused");

        var registro = Registrar(5, 42, falha);

        // Write não recebe o e-mail nem o nome da categoria: só os identificadores numéricos.
        Assert.Equal(42L, registro.Campos["UserId"]);
        Assert.DoesNotContain("a@exemplo.com", registro.MensagemFormatada);
        foreach (var campo in CamposProprios)
            Assert.DoesNotContain("Teste", Convert.ToString(registro.Campos[campo]));
    }

    [Fact]
    public void Write_ErroComNomeEValor_MantemNoErroCompletoESemNomeOuValorNosCamposProprios()
    {
        var falha = CriarFalha("Falha em Mercado, valor 50,00", "Connection refused");

        var registro = Registrar(7, 42, falha);

        Assert.Contains("Falha em Mercado, valor 50,00", ErroCompleto(registro));
        Assert.Contains("---> System.TimeoutException: Connection refused", ErroCompleto(registro));
        Assert.Contains(nameof(LancarFalhaInterna), ErroCompleto(registro));
        foreach (var campo in CamposProprios)
        {
            var valor = Convert.ToString(registro.Campos[campo]);
            Assert.DoesNotContain("Mercado", valor);
            Assert.DoesNotContain("50,00", valor);
            Assert.DoesNotContain("120,00", valor);
            Assert.DoesNotContain("35,90", valor);
        }
    }

    [Fact]
    public void Write_ErroComUmEmail_SubstituiOEmailPorAsteriscosNoErroCompleto()
    {
        var falha = CriarFalha("Erro ao executar o comando no banco.", "Falha ao consultar dados de ana@exemplo.com: Connection refused");

        var registro = Registrar(5, 42, falha);

        var erro = ErroCompleto(registro);
        Assert.Contains("Falha ao consultar dados de ***: Connection refused", erro);
        Assert.Contains("Erro ao executar o comando no banco.", erro);
        Assert.Contains(nameof(LancarFalhaInterna), erro);
        Assert.DoesNotContain("ana@exemplo.com", erro);
        Assert.DoesNotContain("ana@exemplo.com", registro.MensagemFormatada);
    }

    [Fact]
    public void Write_ErroComVariosEmails_SubstituiCadaEmailPorAsteriscosNoErroCompleto()
    {
        var falha = CriarFalha("Conflito entre ana@exemplo.com e bia@exemplo.com", "Connection refused");

        var registro = Registrar(5, 42, falha);

        var erro = ErroCompleto(registro);
        Assert.Contains("Conflito entre *** e ***", erro);
        Assert.Contains("---> System.TimeoutException: Connection refused", erro);
        Assert.Contains(nameof(LancarFalhaInterna), erro);
        Assert.DoesNotContain("ana@exemplo.com", registro.MensagemFormatada);
        Assert.DoesNotContain("bia@exemplo.com", registro.MensagemFormatada);
    }

    [Fact]
    public void Write_ErroSemEmail_RegistraOErroCompletoSemNenhumaSubstituicao()
    {
        var falha = CriarFalha("Erro ao executar o comando no banco.", "Connection refused");

        var registro = Registrar(5, 42, falha);

        var erro = ErroCompleto(registro);
        Assert.Equal(falha.ToString(), erro);
        Assert.Contains("Connection refused", erro);
        Assert.DoesNotContain("***", erro);
    }

    [Fact]
    public void Write_QualquerFalha_NaoPassaAExcecaoComoObjetoAoLogger()
    {
        var falha = CriarFalha("Falha ao consultar dados de ana@exemplo.com", "Connection refused");

        var registro = Registrar(5, 42, falha);

        Assert.Null(registro.ExcecaoPassada);
        Assert.DoesNotContain(registro.Campos.Values, v => v is Exception);
    }
}
