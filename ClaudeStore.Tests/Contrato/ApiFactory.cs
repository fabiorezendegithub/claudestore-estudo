using ClaudeStore.Api;
using ClaudeStore.Api.Common.Logging;
using ClaudeStore.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ClaudeStore.Tests.Contrato;

// API em memória para os testes de contrato (D9).
// ApiConfiguration é só o marcador do assembly da Api: evita a ambiguidade entre o Program da Api e o do Web.
public sealed class ApiFactory(bool falharAoExcluirCategoria = false, bool violarChaveEstrangeiraAoExcluirCategoria = false, bool simularExclusaoConcorrenteDaCategoria = false) : WebApplicationFactory<ApiConfiguration>
{
    // Texto de exemplo, sem servidor real: só evita a exceção de AddDataContexts na subida.
    private const string ConnectionStringFalsa = "Host=localhost;Database=teste-contrato";

    private const string Ambiente = "Testing";

    // Variáveis do processo de teste, definidas antes de qualquer host subir: o Program lê a connection string
    // antes do Build (AddConfiguration), e variável de ambiente vence o "DefaultConnection": "" do appsettings.json
    // (um UseSetting poderia chegar tarde ou ser sobrescrito por ele). Mesmo valor falso para todas as fábricas.
    static ApiFactory()
    {
        Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", ConnectionStringFalsa);
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", Ambiente);
    }

    // Gerado uma vez por fábrica: todos os scopes da mesma fábrica veem o mesmo banco.
    private readonly string _nomeDoBanco = $"contrato-{Guid.NewGuid():N}";

    public FailureLogFalso FailureLog { get; } = new();

    // Só com violarChaveEstrangeiraAoExcluirCategoria. O teste a define depois de semear, quando já tem a fábrica e o id.
    public Func<DbContext, Task>? AntesDaViolacaoDeChaveEstrangeira { get; set; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // "Testing" (e não Development): não carrega user-secrets nem appsettings.Development.json.
        // Nem Production: lá o cookie exige HTTPS e o TestServer usa http.
        // Repetido aqui porque a fábrica, por padrão, força Development.
        builder.UseEnvironment(Ambiente);

        builder.ConfigureTestServices(services =>
        {
            // Remove o registro do Npgsql; no EF Core 9+ a configuração do provider fica em IDbContextOptionsConfiguration.
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();

            services.AddDbContext<AppDbContext>(options =>
            {
                options
                    .UseInMemoryDatabase(_nomeDoBanco)
                    // Uma fábrica por teste cria muitos provedores internos do EF; o aviso não interessa aqui.
                    .ConfigureWarnings(w => w.Ignore(CoreEventId.ManyServiceProvidersCreatedWarning));

                if (falharAoExcluirCategoria)
                    options.AddInterceptors(new FalhaAoExcluirCategoriaInterceptor());

                if (violarChaveEstrangeiraAoExcluirCategoria)
                    options.AddInterceptors(new ViolacaoDeChaveEstrangeiraAoExcluirCategoriaInterceptor(
                        contexto => AntesDaViolacaoDeChaveEstrangeira?.Invoke(contexto) ?? Task.CompletedTask));

                if (simularExclusaoConcorrenteDaCategoria)
                    options.AddInterceptors(new ExclusaoConcorrenteDaCategoriaInterceptor());
            });

            services.RemoveAll<IFailureLog>();
            services.AddSingleton<IFailureLog>(FailureLog);
        });
    }
}
