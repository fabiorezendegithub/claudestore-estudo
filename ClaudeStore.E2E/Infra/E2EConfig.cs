namespace ClaudeStore.E2E.Infra;

// Endereços e opções por variável de ambiente, com os padrões do docker compose.
public static class E2EConfig
{
    // Endereço da Web (Blazor WebAssembly servido pelo nginx do Docker).
    public static string WebUrl => Read("E2E_WEB_URL", "http://localhost:5000");

    // Endereço da API usado SÓ pelos testes para criar conta, categorias e lançamentos.
    // A Web continua chamando o endereço gravado em ClaudeStore.Web/wwwroot/appsettings.json.
    public static string ApiUrl => Read("E2E_API_URL", "http://localhost:5500");

    // E2E_HEADED=1 (ou "true") abre o navegador visível para assistir ao teste; sem a variável, roda
    // escondido (headless). E2E_HEADLESS=false continua valendo como outra forma de pedir o mesmo.
    public static bool Headless =>
        !IsOn(Environment.GetEnvironmentVariable("E2E_HEADED"))
        && !string.Equals(Environment.GetEnvironmentVariable("E2E_HEADLESS"), "false", StringComparison.OrdinalIgnoreCase);

    // E2E_SLOWMO=500 põe uma pausa de 500 ms entre as ações do Playwright, para dar tempo de
    // acompanhar com os olhos. Sem a variável (ou com valor inválido), não há pausa.
    public static float SlowMoMs =>
        float.TryParse(Environment.GetEnvironmentVariable("E2E_SLOWMO"),
            System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var ms) && ms > 0
            ? ms
            : 0;

    private static bool IsOn(string? value)
        => value is "1" || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);

    // Tempo máximo das esperas do Playwright (ações e Expect). Não é espera fixa: a asserção
    // termina assim que a condição vale. 15 s cobrem a carga inicial do Blazor WebAssembly.
    public const float TimeoutMs = 15_000;

    private static string Read(string name, string fallback)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(value) ? fallback : value.TrimEnd('/');
    }
}
