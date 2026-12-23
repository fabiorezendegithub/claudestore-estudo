namespace ClaudeStore.Api.Endpoints;

// Falha plantada de propósito para a prova do D12. Não mesclar.
public static class ProvaSast
{
    public static void Map(WebApplication app) =>
        app.MapGet("/prova-sast", (string arquivo) => File.ReadAllText(arquivo));
}
