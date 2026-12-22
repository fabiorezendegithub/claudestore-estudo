using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace ClaudeStore.E2E.Infra;

// Base dos testes de interface (tarefa 7.3).
// - Um BrowserContext por teste (cookies isolados), com trace gravado durante o teste e salvo
//   em bin/<config>/net10.0/traces/<teste>.zip SOMENTE se o teste falhou ("retain-on-failure").
// - Conta de teste nova por teste, gerada em tempo de execução; nenhum segredo no repositório.
// - Login pela própria tela de login da Web; categorias e lançamentos semeados pela API real,
//   reaproveitando o cookie que o login pela tela gravou no contexto.
//
// Como a falha é detectada no xUnit 2 sem pacote extra: todo teste roda o corpo dentro de
// RunAsync, que marca _failed no catch e relança a exceção; DisposeAsync (IAsyncLifetime)
// consulta a marca para decidir se salva o trace.
public abstract class E2ETestBase(PlaywrightFixture fixture) : IAsyncLifetime
{
    // Textos da tela, copiados do código real:
    // ClaudeStore.Web/Pages/Categories/ListCategories.razor(.cs) e ClaudeStore.Api/Handlers/CategoryHandler.cs.
    protected const string DeleteButtonName = "Excluir";      // aria-label do botão da linha
    protected const string ConfirmButtonName = "EXCLUIR";     // yesText do diálogo de confirmação
    protected const string NotFoundMessage = "Categoria não encontrada";

    protected static string DeletedMessage(string title) => $"Categoria {title} excluída";

    protected static string BlockedMessage(string title, int count)
        => count == 1
            ? $"Não é possível excluir a categoria {title}: ela possui 1 lançamento. Exclua ou mova o lançamento antes."
            : $"Não é possível excluir a categoria {title}: ela possui {count} lançamentos. Exclua ou mova os lançamentos antes.";

    // Trecho comum a todas as formas da mensagem de bloqueio, para as asserções de ausência.
    // Use com Page.GetByText (busca por trecho); Message() exige o texto inteiro e nunca o acharia.
    protected const string BlockedFragment = "Não é possível excluir a categoria";

    protected static string GenericFailureMessage(string title)
        => $"Não foi possível excluir a categoria {title}. Tente novamente em instantes.";

    protected const int Deposit = 1;   // ETransactionType.Deposit
    protected const int Withdraw = 2;  // ETransactionType.Withdraw

    private bool _failed;
    private string _testName = "teste";

    protected IBrowserContext Context { get; private set; } = null!;
    protected IPage Page { get; private set; } = null!;
    protected string Email { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        Context = await fixture.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            BaseURL = E2EConfig.WebUrl,
            // A Web publicada registra um service worker (service-worker.published.js) que repete
            // TODA requisição com fetch(event.request), inclusive as chamadas à API. Requisições
            // feitas pelo service worker não passam por page.RouteAsync nem pelos eventos da página,
            // e ele ainda pode servir arquivos antigos do cache. Bloqueado, o navegador fala direto
            // com a rede e a interceptação do teste de pedido repetido (7.7) enxerga o DELETE.
            ServiceWorkers = ServiceWorkerPolicy.Block
        });
        Context.SetDefaultTimeout(E2EConfig.TimeoutMs);

        await Context.Tracing.StartAsync(new TracingStartOptions
        {
            Screenshots = true,
            Snapshots = true,
            Sources = true
        });

        Page = await Context.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        // InitializeAsync pode ter falhado antes de abrir o contexto.
        if (Context is null)
            return;

        try
        {
            if (_failed)
            {
                Directory.CreateDirectory(TracesDirectory);
                var path = Path.Combine(TracesDirectory, $"{SafeFileName(_testName)}.zip");
                await Context.Tracing.StopAsync(new TracingStopOptions { Path = path });
            }
            else
            {
                await Context.Tracing.StopAsync();
            }
        }
        catch (PlaywrightException)
        {
            // O trace é auxílio de diagnóstico; não pode mascarar o resultado do teste.
        }

        try
        {
            await Context.CloseAsync();
        }
        catch (PlaywrightException)
        {
        }
    }

    // Envolve o corpo de cada teste para saber, no DisposeAsync, se ele falhou.
    protected async Task RunAsync(
        Func<Task> body,
        string? variant = null,
        [CallerMemberName] string testName = "")
    {
        _testName = variant is null ? testName : $"{testName}-{variant}";

        try
        {
            await body();
        }
        catch
        {
            _failed = true;
            await SaveScreenshotsAsync();
            throw;
        }
    }

    private static string TracesDirectory => Path.Combine(AppContext.BaseDirectory, "traces");

    private static string SafeFileName(string name)
        => string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));

    // Screenshot de cada aba aberta no momento da falha (o trace também guarda screenshots).
    private async Task SaveScreenshotsAsync()
    {
        Directory.CreateDirectory(TracesDirectory);
        var pages = Context.Pages;
        for (var i = 0; i < pages.Count; i++)
        {
            try
            {
                var path = Path.Combine(TracesDirectory, $"{SafeFileName(_testName)}-aba{i + 1}.png");
                await pages[i].ScreenshotAsync(new PageScreenshotOptions { Path = path, FullPage = true });
            }
            catch (PlaywrightException)
            {
            }
        }
    }

    #region Conta de teste e login pela tela

    // Cria a conta pela API real (POST /v1/Identity/register, do MapIdentityApi) e entra pela tela.
    // E-mail e senha são gerados agora e descartados no fim do teste; a conta fica no banco local.
    // A senha atende à política padrão do Identity: maiúscula, minúscula, dígito e símbolo, 6+ caracteres.
    protected async Task CreateAccountAndLoginAsync()
    {
        var id = Guid.NewGuid().ToString("N");
        Email = $"e2e-{id}@teste.local";
        var password = $"Senha#1{id}";

        await RegisterAccountAsync(Context, Email, password);

        await Page.GotoAsync("/login");

        var emailField = Page.GetByLabel("E-mail", new PageGetByLabelOptions { Exact = true });
        await emailField.FillAsync(Email);
        // MudTextField sem Immediate só grava o valor no evento change, que sai ao perder o foco.
        await emailField.PressAsync("Tab");

        var passwordField = Page.GetByLabel("Senha", new PageGetByLabelOptions { Exact = true });
        await passwordField.FillAsync(password);
        await passwordField.PressAsync("Tab");

        await Page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "ENTRAR", Exact = true })
            .ClickAsync();

        // A barra superior (MainLayout) mostra o nome do usuário autenticado, que é o e-mail.
        await Expect(Page.GetByText(Email, new PageGetByTextOptions { Exact = true })).ToBeVisibleAsync();
    }

    // Segunda conta, em outro contexto do navegador (cookies próprios), só para semear dados de outro usuário.
    // Entra pela API: o cookie fica no contexto devolvido, que quem chama deve fechar.
    protected async Task<IBrowserContext> CreateOtherAccountContextAsync()
    {
        var id = Guid.NewGuid().ToString("N");
        var email = $"e2e-{id}@teste.local";
        var password = $"Senha#1{id}";

        var context = await fixture.Browser.NewContextAsync();
        try
        {
            await RegisterAccountAsync(context, email, password);
            var response = await context.APIRequest.PostAsync($"{E2EConfig.ApiUrl}/v1/Identity/login?useCookies=true",
                new APIRequestContextOptions
                {
                    Headers = JsonHeaders,
                    DataObject = new { email, password }
                });
            await EnsureStatusAsync(response, 200, "entrar com a segunda conta de teste");
            return context;
        }
        catch
        {
            await context.CloseAsync();
            throw;
        }
    }

    private static async Task RegisterAccountAsync(IBrowserContext context, string email, string password)
    {
        var response = await context.APIRequest.PostAsync($"{E2EConfig.ApiUrl}/v1/Identity/register",
            new APIRequestContextOptions
            {
                Headers = JsonHeaders,
                DataObject = new { email, password }
            });
        await EnsureStatusAsync(response, 200, "criar a conta de teste");
    }

    #endregion

    #region Dados de teste pela API (cookie do login pela tela)

    // Por que a API e não a tela para semear: é mais simples e mais estável (sem depender de outras
    // telas). O login pela tela grava o cookie do Identity no contexto do navegador. Em Development,
    // AddSecurity não muda o cookie (SameSite=Lax, sem Secure), e localhost:5000 e localhost:5500 são o
    // mesmo host para cookie, então Context.APIRequest, que usa os cookies do contexto, chega à API
    // autenticado. CORS não se aplica ao APIRequest (não é o navegador). O cabeçalho X-Requested-With
    // faz o Identity responder 401 em vez de 302 se o cookie faltar, deixando o erro claro.
    private static readonly Dictionary<string, string> JsonHeaders = new()
    {
        ["X-Requested-With"] = "XMLHttpRequest"
    };

    // context: o da segunda conta; sem ele, a conta principal do teste.
    protected async Task<long> CreateCategoryAsync(string title, IBrowserContext? context = null)
    {
        var response = await (context ?? Context).APIRequest.PostAsync($"{E2EConfig.ApiUrl}/v1/categories",
            new APIRequestContextOptions
            {
                Headers = JsonHeaders,
                DataObject = new { title, description = "Criada pelo teste E2E" }
            });
        await EnsureStatusAsync(response, 201, $"criar a categoria {title}");
        return await ReadDataIdAsync(response);
    }

    // amount sempre positivo: para saque (Withdraw) a API grava o valor negativo.
    // paidOrReceivedAt nulo = lançamento sem data de pagamento/recebimento.
    protected async Task<long> CreateTransactionAsync(
        long categoryId, string title, decimal amount, int type, DateTime? paidOrReceivedAt,
        IBrowserContext? context = null)
    {
        var response = await (context ?? Context).APIRequest.PostAsync($"{E2EConfig.ApiUrl}/v1/transactions",
            new APIRequestContextOptions
            {
                Headers = JsonHeaders,
                DataObject = TransactionBody(categoryId, title, amount, type, paidOrReceivedAt)
            });
        await EnsureStatusAsync(response, 201, $"criar o lançamento {title}");
        return await ReadDataIdAsync(response);
    }

    // A edição de lançamento (PUT) troca todos os campos; serve para mover o lançamento de categoria.
    protected async Task UpdateTransactionAsync(
        long transactionId, long categoryId, string title, decimal amount, int type, DateTime? paidOrReceivedAt)
    {
        var response = await Context.APIRequest.PutAsync($"{E2EConfig.ApiUrl}/v1/transactions/{transactionId}",
            new APIRequestContextOptions
            {
                Headers = JsonHeaders,
                DataObject = TransactionBody(categoryId, title, amount, type, paidOrReceivedAt)
            });
        await EnsureStatusAsync(response, 200, $"editar o lançamento {transactionId}");
    }

    // Exclui só o lançamento que o próprio teste criou.
    protected async Task DeleteTransactionAsync(long transactionId)
    {
        var response = await Context.APIRequest.DeleteAsync($"{E2EConfig.ApiUrl}/v1/transactions/{transactionId}",
            new APIRequestContextOptions { Headers = JsonHeaders });
        await EnsureStatusAsync(response, 200, $"excluir o lançamento {transactionId}");
    }

    // Status da consulta da categoria pelo id: 200 se existe; 400 se não existe (o endpoint devolve
    // BadRequest para "Categoria não encontrada").
    protected async Task<int> GetCategoryStatusAsync(long categoryId)
    {
        var response = await Context.APIRequest.GetAsync($"{E2EConfig.ApiUrl}/v1/categories/{categoryId}",
            new APIRequestContextOptions { Headers = JsonHeaders });
        return response.Status;
    }

    private static object TransactionBody(
        long categoryId, string title, decimal amount, int type, DateTime? paidOrReceivedAt)
        => new
        {
            title,
            amount,
            type,
            // Texto ISO 8601 em UTC (ou null), para não depender da serialização de DateTime.
            paidOrReceivedAt = paidOrReceivedAt?.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ"),
            categoryId
        };

    private static async Task EnsureStatusAsync(IAPIResponse response, int expected, string action)
    {
        if (response.Status == expected)
            return;

        var body = await response.TextAsync();
        throw new InvalidOperationException(
            $"Falha ao {action}: status {response.Status} (esperado {expected}). Corpo: {body}");
    }

    private static async Task<long> ReadDataIdAsync(IAPIResponse response)
    {
        var json = await response.JsonAsync()
                   ?? throw new InvalidOperationException("Resposta da API sem corpo JSON.");
        return json.GetProperty("data").GetProperty("id").GetInt64();
    }

    #endregion

    #region Tela de categorias

    protected async Task OpenCategoriesAsync(IPage page)
        => await page.GotoAsync("/categorias");

    // Linha da categoria na lista: a linha que contém um elemento com exatamente o título.
    // O texto exato (e não o papel cell) não depende de a tabela do MudDataGrid expor "cell" ou
    // "gridcell". O nome da categoria também aparece no snackbar e no diálogo, mas fora de uma linha.
    // Cada teste usa conta própria, então o título é único na lista.
    protected static ILocator CategoryRow(IPage page, string title)
        => page.GetByRole(AriaRole.Row).Filter(new LocatorFilterOptions
        {
            Has = page.GetByText(title, new PageGetByTextOptions { Exact = true })
        });

    // Exact = true é obrigatório: sem ele "Excluir" também casaria com "EXCLUIR" do diálogo
    // (a comparação padrão do Playwright é por trecho e sem diferenciar maiúsculas).
    protected static ILocator DeleteButton(IPage page, string title)
        => CategoryRow(page, title)
            .GetByRole(AriaRole.Button, new LocatorGetByRoleOptions { Name = DeleteButtonName, Exact = true });

    protected static ILocator ConfirmButton(IPage page)
        => page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = ConfirmButtonName, Exact = true });

    protected static ILocator Message(IPage page, string text)
        => page.GetByText(text, new PageGetByTextOptions { Exact = true });

    // Clica no botão de excluir da linha e confirma no diálogo do MudBlazor.
    protected static async Task ConfirmDeletionAsync(IPage page, string title)
    {
        await DeleteButton(page, title).ClickAsync();
        await ConfirmButton(page).ClickAsync();
    }

    #endregion
}
