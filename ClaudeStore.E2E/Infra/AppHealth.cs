using System.Diagnostics;
using System.Net;
using System.Text;

namespace ClaudeStore.E2E.Infra;

// Consultas de saúde por HTTP usadas pelos testes que param contêineres (tarefa 7.9a).
// Não é espera de interface: é um laço de consulta com intervalo curto e prazo máximo, que termina
// assim que a condição vale. Nenhuma consulta escreve no banco.
public static class AppHealth
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);

    // Prazo para a aplicação inteira voltar depois do `docker compose start`: a API reaplica as
    // migrations na subida e o PostgreSQL leva alguns segundos para aceitar conexões.
    private static readonly TimeSpan ReadyTimeout = TimeSpan.FromSeconds(90);

    private static readonly TimeSpan ShortTimeout = TimeSpan.FromSeconds(30);

    // Sem cookies: as sondas são anônimas e não interferem na sessão do navegador.
    private static readonly HttpClient Client = new(new SocketsHttpHandler { UseCookies = false })
    {
        Timeout = TimeSpan.FromSeconds(5)
    };

    // API, banco (pela API) e Web respondendo. A sonda do banco precisa dar certo duas vezes: depois
    // de religado, o pool do Npgsql da API ainda pode ter conexões derrubadas, que falham uma vez.
    public static async Task WaitUntilReadyAsync()
    {
        var deadline = Stopwatch.StartNew();
        await WaitUntilAsync(IsApiUpAsync, Remaining(deadline), "a API responder em GET /");
        await WaitUntilAsync(IsDatabaseUpAsync, Remaining(deadline), "a API voltar a consultar o banco");
        await WaitUntilAsync(IsDatabaseUpAsync, Remaining(deadline), "a API consultar o banco de novo");
        await WaitUntilAsync(IsWebUpAsync, Remaining(deadline), "a Web responder em GET /");
    }

    // Depois de `docker compose stop api`: confirma que a API deixou de responder.
    public static Task WaitUntilApiDownAsync()
        => WaitUntilAsync(async () => !await IsApiUpAsync(), ShortTimeout, "a API deixar de responder");

    // Depois de `docker compose stop postgres`: o cenário exige a API no ar. Se ela não responde,
    // o teste falha aqui com mensagem clara, em vez de passar pelo caminho de falha de comunicação.
    public static Task EnsureApiUpAsync()
        => WaitUntilAsync(IsApiUpAsync, ShortTimeout,
            "a API continuar respondendo com o banco parado (o compose parou a API junto?)");

    // GET {ApiUrl}/ é anônimo e devolve {"message":"Ok"} sem tocar no banco (Endpoint.cs).
    private static async Task<bool> IsApiUpAsync()
    {
        try
        {
            using var response = await Client.GetAsync($"{E2EConfig.ApiUrl}/");
            return response.StatusCode == HttpStatusCode.OK;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return false;
        }
    }

    // Login com uma conta que não existe (e-mail e senha gerados agora): o Identity consulta o
    // usuário no banco e responde 401 se o banco respondeu; com o banco fora, a consulta lança
    // exceção e a resposta é 5xx. Não cria nada no banco e não grava cookie.
    private static async Task<bool> IsDatabaseUpAsync()
    {
        var id = Guid.NewGuid().ToString("N");
        var json = $"{{\"email\":\"e2e-sonda-{id}@teste.local\",\"password\":\"Sonda#1{id}\"}}";

        try
        {
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            using var response = await Client.PostAsync($"{E2EConfig.ApiUrl}/v1/Identity/login?useCookies=true", content);
            var status = (int)response.StatusCode;
            return status is >= 400 and < 500;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return false;
        }
    }

    private static async Task<bool> IsWebUpAsync()
    {
        try
        {
            using var response = await Client.GetAsync($"{E2EConfig.WebUrl}/");
            return response.StatusCode == HttpStatusCode.OK;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return false;
        }
    }

    private static TimeSpan Remaining(Stopwatch elapsed)
    {
        var remaining = ReadyTimeout - elapsed.Elapsed;
        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }

    private static async Task WaitUntilAsync(Func<Task<bool>> condition, TimeSpan timeout, string what)
    {
        var elapsed = Stopwatch.StartNew();
        while (true)
        {
            if (await condition())
                return;

            if (elapsed.Elapsed >= timeout)
                throw new TimeoutException(
                    $"Tempo esgotado ({timeout.TotalSeconds:0} s) esperando {what}. " +
                    $"API: {E2EConfig.ApiUrl}; Web: {E2EConfig.WebUrl}.");

            await Task.Delay(PollInterval);
        }
    }
}
