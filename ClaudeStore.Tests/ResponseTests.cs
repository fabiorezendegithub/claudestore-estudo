using System.Text.Json;
using ClaudeStore.Core.Responses;

namespace ClaudeStore.Tests;

// Teste de caracterização: fixa o comportamento atual (tarefa 2.4 do D8); será alterado quando a mudança for implementada.
// Usa JsonSerializerDefaults.Web, as mesmas opções de HttpContentJsonExtensions.ReadFromJsonAsync (Web) e da Minimal API.
public class ResponseTests
{
    private static Response<string> IdaEVolta(Response<string> original)
    {
        var json = JsonSerializer.Serialize(original, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        return JsonSerializer.Deserialize<Response<string>>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }

    [Theory]
    [InlineData(400)]
    [InlineData(404)]
    [InlineData(500)]
    public void Deserializar_ResponseComCodigoDeFalha_CodeVoltaComoDefault200(int codigo)
    {
        var original = new Response<string>("dado", codigo, "mensagem");

        var volta = IdaEVolta(original);

        Assert.Equal(codigo, original.Code);
        Assert.Equal(200, volta.Code);
        Assert.Equal("mensagem", volta.Message);
        Assert.Equal("dado", volta.Data);
    }

    [Fact]
    public void Serializar_Response_IncluiCodeNoJsonMasNaoIsSuccess()
    {
        var json = JsonSerializer.Serialize(
            new Response<string>("dado", 500, "x"),
            new JsonSerializerOptions(JsonSerializerDefaults.Web));

        using var doc = JsonDocument.Parse(json);
        Assert.True(doc.RootElement.TryGetProperty("code", out var code));
        Assert.Equal(500, code.GetInt32());
        Assert.False(doc.RootElement.TryGetProperty("isSuccess", out _));
    }

    [Theory]
    [InlineData(400)]
    [InlineData(404)]
    [InlineData(500)]
    public void Deserializar_ResponseComCodigoDeFalha_IsSuccessFicaVerdadeiro(int codigo)
    {
        var original = new Response<string>(null, codigo, "falha");

        var volta = IdaEVolta(original);

        Assert.False(original.IsSuccess);
        Assert.True(volta.IsSuccess);
    }

    [Fact]
    public void Construtor_ResponseSemCodigoInformado_UsaDefault200EIsSuccessVerdadeiro()
    {
        var response = new Response<string>("dado");

        Assert.Equal(200, response.Code);
        Assert.True(response.IsSuccess);
    }
}
