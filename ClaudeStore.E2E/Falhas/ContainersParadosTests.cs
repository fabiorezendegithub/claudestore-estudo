using ClaudeStore.E2E.Infra;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ClaudeStore.E2E.Falhas;

// Tarefa 7.9a: falhas reproduzidas parando contêineres do docker compose (só `stop` e `start`).
// - API parada: a Web continua no ar e o navegador não alcança a API (falha de comunicação).
// - Banco parado com a API no ar: a API devolve 500 com texto fixo (falha inesperada).
// Em cada teste, a conta, a categoria e a lista carregada na tela vêm ANTES de parar o contêiner;
// depois disso a tela não recarrega nada, só clica em excluir. DockerCompose.WhileStoppedAsync religa
// postgres, api e web no fim, com o teste passando ou falhando, e espera a aplicação responder.
// A ordem dos testes não importa: cada um começa e termina com tudo no ar.
// Filtro para pular estes testes: --filter "Categoria!=ParaContainers" (ver LEIAME.md).
[Collection(E2ECollection.Name)]
[Trait("Categoria", "ParaContainers")]
public class ContainersParadosTests(PlaywrightFixture fixture) : E2ETestBase(fixture)
{
    private const string Teste = "Teste";

    // Com o banco parado, a API pode levar alguns segundos para desistir da conexão (o tempo-limite
    // padrão de conexão do Npgsql é 15 s, igual ao das esperas comuns). Tempo maior só aqui.
    private const float FailureTimeoutMs = 60_000;

    // Trechos de texto técnico que não podem chegar à tela: o do cenário e o que o EF Core gravou
    // com o banco parado na caracterização do D8 (estudo/d8/03-caracterizacao-delete-categoria.md).
    private const string ConnectionRefused = "Connection refused";
    private const string TransientFailure = "transient failure";

    [Fact(DisplayName = "Servidor indisponível mostra a mensagem genérica")]
    public Task ExcluirCategoria_ComAApiParada_MostraMensagemGenericaEMantemNaLista() => RunAsync(async () =>
    {
        await CreateAccountAndLoginAsync();
        await CreateCategoryAsync(Teste);
        await OpenCategoriesAsync(Page);
        await Expect(CategoryRow(Page, Teste)).ToBeVisibleAsync();

        await DockerCompose.WhileStoppedAsync(DockerCompose.Api, async () =>
        {
            await AppHealth.WaitUntilApiDownAsync();

            await ConfirmDeletionAsync(Page, Teste);

            await Expect(Message(Page, GenericFailureMessage(Teste)))
                .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = FailureTimeoutMs });
            await Expect(CategoryRow(Page, Teste)).ToBeVisibleAsync();
            await Expect(Message(Page, DeletedMessage(Teste))).ToHaveCountAsync(0);
        });
    });

    [Fact(DisplayName = "Falha inesperada mostra somente a mensagem genérica")]
    public Task ExcluirCategoria_ComOBancoParado_MostraSomenteAMensagemGenerica() => RunAsync(async () =>
    {
        await CreateAccountAndLoginAsync();
        await CreateCategoryAsync(Teste);
        await OpenCategoriesAsync(Page);
        await Expect(CategoryRow(Page, Teste)).ToBeVisibleAsync();

        await DockerCompose.WhileStoppedAsync(DockerCompose.Postgres, async () =>
        {
            await AppHealth.EnsureApiUpAsync();

            var response = await ConfirmDeletionAndWaitForDeleteResponseAsync(Teste);

            // 500 prova que a API recebeu o pedido e falhou (e não que o navegador deixou de alcançá-la,
            // caminho que mostraria a mesma mensagem genérica).
            Assert.Equal(500, response.Status);
            await Expect(Message(Page, GenericFailureMessage(Teste)))
                .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = FailureTimeoutMs });
            await Expect(Page.GetByText(ConnectionRefused)).ToHaveCountAsync(0);
            await Expect(Page.GetByText(TransientFailure)).ToHaveCountAsync(0);
            await Expect(Message(Page, DeletedMessage(Teste))).ToHaveCountAsync(0);
            await Expect(Message(Page, BlockedMessage(Teste))).ToHaveCountAsync(0);
            await Expect(CategoryRow(Page, Teste)).ToBeVisibleAsync();
        });
    });

    [Fact(DisplayName = "Falha inesperada não é anunciada como exclusão")]
    public Task ExcluirCategoria_ComOBancoParado_MantemNaListaSemAnunciarExclusao() => RunAsync(async () =>
    {
        await CreateAccountAndLoginAsync();
        var categoryId = await CreateCategoryAsync(Teste);
        await OpenCategoriesAsync(Page);
        await Expect(CategoryRow(Page, Teste)).ToBeVisibleAsync();

        await DockerCompose.WhileStoppedAsync(DockerCompose.Postgres, async () =>
        {
            await AppHealth.EnsureApiUpAsync();

            var response = await ConfirmDeletionAndWaitForDeleteResponseAsync(Teste);

            Assert.Equal(500, response.Status);
            // A mensagem genérica marca que a tela já tratou a resposta; só então a ausência do
            // anúncio de exclusão vale como prova.
            await Expect(Message(Page, GenericFailureMessage(Teste)))
                .ToBeVisibleAsync(new LocatorAssertionsToBeVisibleOptions { Timeout = FailureTimeoutMs });
            await Expect(Message(Page, DeletedMessage(Teste))).ToHaveCountAsync(0);
            await Expect(CategoryRow(Page, Teste)).ToBeVisibleAsync();
        });

        // Banco religado (a API não foi reiniciada, então o cookie do login continua valendo):
        // a categoria continua existindo no servidor.
        Assert.Equal(200, await GetCategoryStatusAsync(categoryId));
    });

    // Clica em excluir, confirma e devolve a resposta do DELETE da categoria, com tempo maior.
    private async Task<IResponse> ConfirmDeletionAndWaitForDeleteResponseAsync(string title)
    {
        await DeleteButton(Page, title).ClickAsync();
        return await Page.RunAndWaitForResponseAsync(
            () => ConfirmButton(Page).ClickAsync(),
            r => r.Request.Method == "DELETE" && r.Url.Contains("/v1/categories/"),
            new PageRunAndWaitForResponseOptions { Timeout = FailureTimeoutMs });
    }
}
