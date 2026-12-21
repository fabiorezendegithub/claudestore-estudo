using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace ClaudeStore.E2E.Infra;

// Para e religa contêineres do docker compose nos testes de falha (tarefas 7.8 e 7.9a).
//
// SÓ dois subcomandos existem aqui, e de propósito: `docker compose stop <serviço>` e
// `docker compose start <serviço>`. Nada de down, down -v, rm, kill, restart, volume ou prune:
// stop/start não apagam contêiner, rede nem volume (os dados do banco ficam no volume postgres-data).
// Os serviços aceitos são os do docker-compose.yml: postgres, api e web.
//
// Diretório de trabalho: a raiz do repositório (pasta com ClaudeStore.slnx e docker-compose.yml),
// achada subindo a partir da pasta do teste; E2E_COMPOSE_DIR substitui a busca.
public static class DockerCompose
{
    public const string Postgres = "postgres";
    public const string Api = "api";
    public const string Web = "web";

    private static readonly string[] AllowedServices = [Postgres, Api, Web];

    // Tempo máximo de cada comando do docker (o stop espera até 10 s pelo encerramento do contêiner).
    private static readonly TimeSpan CommandTimeout = TimeSpan.FromSeconds(120);

    // Para os serviços, roda whileStopped e religa TODOS os serviços (postgres, api e web) no fim,
    // tenha o teste passado ou falhado, esperando a aplicação voltar a responder.
    // - Religar os três cobre o caso (não verificado) de o compose parar também um dependente;
    //   `start` num contêiner que já está no ar não faz nada.
    // - Se o teste falhou e o religamento deu certo, a exceção original sobe intacta.
    // - Se o teste falhou e o religamento também, sobe um AggregateException com as duas, nesta ordem:
    //   a original não é escondida e o ambiente parado não passa despercebido.
    // - Se o docker não foi encontrado, nada foi parado: não tenta religar.
    // Ctrl+C mata o processo de teste e o finally não roda: aí o conserto é `docker compose start`.
    public static async Task WhileStoppedAsync(string service, Func<Task> whileStopped)
    {
        Exception? failure = null;
        try
        {
            await StopAsync(service);
            await whileStopped();
        }
        catch (Exception ex)
        {
            failure = ex;
            throw;
        }
        finally
        {
            if (failure is not DockerComposeUnavailableException)
                await RestoreAsync(failure);
        }
    }

    public static Task StopAsync(params string[] services) => RunAsync("stop", services);

    public static Task StartAsync(params string[] services) => RunAsync("start", services);

    private static async Task RestoreAsync(Exception? failure)
    {
        try
        {
            await StartAsync(Postgres, Api, Web);
            await AppHealth.WaitUntilReadyAsync();
        }
        catch (Exception restoreFailure) when (failure is not null)
        {
            throw new AggregateException(
                "O teste falhou e o religamento dos contêineres também falhou. " +
                "Rode `docker compose start` na raiz do repositório (nunca `down -v`).",
                failure, restoreFailure);
        }
        catch (Exception restoreFailure)
        {
            // Teste passou, religamento falhou: o teste falha, com a causa original do religamento.
            throw new InvalidOperationException(
                "O teste passou, mas o religamento dos contêineres falhou. " +
                "Rode `docker compose start` na raiz do repositório (nunca `down -v`). " +
                $"Causa: {restoreFailure.Message}", restoreFailure);
        }
    }

    private static async Task RunAsync(string verb, string[] services)
    {
        // Lista fechada: só stop/start e só os serviços do docker-compose.yml.
        if (verb is not ("stop" or "start"))
            throw new ArgumentException($"Subcomando não permitido: {verb}.", nameof(verb));
        if (services.Length == 0)
            throw new ArgumentException("Informe ao menos um serviço.", nameof(services));
        foreach (var service in services)
            if (!AllowedServices.Contains(service))
                throw new ArgumentException($"Serviço não permitido: {service}.", nameof(services));

        var directory = ComposeDirectory;
        var startInfo = new ProcessStartInfo("docker")
        {
            WorkingDirectory = directory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        startInfo.ArgumentList.Add("compose");
        startInfo.ArgumentList.Add(verb);
        foreach (var service in services)
            startInfo.ArgumentList.Add(service);

        var command = $"docker compose {verb} {string.Join(' ', services)}";

        Process? process;
        try
        {
            process = Process.Start(startInfo);
        }
        catch (Win32Exception ex)
        {
            throw new DockerComposeUnavailableException(
                $"Não foi possível rodar `{command}`: o comando `docker` não foi encontrado no PATH. " +
                "Instale/abra o Docker Desktop ou rode só os outros testes com " +
                "--filter \"Categoria!=ParaContainers\".", ex);
        }

        if (process is null)
            throw new DockerComposeUnavailableException($"Não foi possível iniciar `{command}`.", null);

        using (process)
        {
            using var timeout = new CancellationTokenSource(CommandTimeout);

            // Lê as duas saídas ao mesmo tempo, antes de esperar o fim, para o processo não travar
            // com o buffer cheio.
            var stdoutTask = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var stderrTask = process.StandardError.ReadToEndAsync(timeout.Token);

            try
            {
                await process.WaitForExitAsync(timeout.Token);
            }
            catch (OperationCanceledException)
            {
                // Encerra só o processo da linha de comando do docker que este teste abriu.
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch (InvalidOperationException)
                {
                    // Já terminou.
                }

                throw new TimeoutException(
                    $"`{command}` não terminou em {CommandTimeout.TotalSeconds:0} s (pasta {directory}). " +
                    "O Docker Desktop está aberto e respondendo?");
            }

            var stdout = await stdoutTask;
            var stderr = await stderrTask;

            if (process.ExitCode != 0)
                throw new InvalidOperationException(
                    $"`{command}` falhou com código {process.ExitCode} (pasta {directory}).{Environment.NewLine}" +
                    $"Saída: {stdout.Trim()}{Environment.NewLine}Erro: {stderr.Trim()}");
        }
    }

    // Raiz do repositório: E2E_COMPOSE_DIR, ou a primeira pasta acima da pasta do teste que tem
    // ClaudeStore.slnx. Nos dois casos, a pasta precisa ter o docker-compose.yml.
    private static string ComposeDirectory
    {
        get
        {
            var overrideDir = Environment.GetEnvironmentVariable("E2E_COMPOSE_DIR");
            var directory = string.IsNullOrWhiteSpace(overrideDir) ? FindRepositoryRoot() : overrideDir;

            if (!File.Exists(Path.Combine(directory, "docker-compose.yml")))
                throw new DockerComposeUnavailableException(
                    $"docker-compose.yml não encontrado em {directory}. Ajuste E2E_COMPOSE_DIR.", null);

            return directory;
        }
    }

    private static string FindRepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "ClaudeStore.slnx")))
                return dir.FullName;

        throw new DockerComposeUnavailableException(
            $"Raiz do repositório (ClaudeStore.slnx) não encontrada acima de {AppContext.BaseDirectory}. " +
            "Defina E2E_COMPOSE_DIR.", null);
    }
}

// O docker não pôde nem ser chamado: nenhum contêiner foi parado, então não há o que religar.
public sealed class DockerComposeUnavailableException(string message, Exception? inner)
    : Exception(message, inner);
