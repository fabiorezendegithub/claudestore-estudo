# D12, passos 1 a 4: esteira de segurança no GitHub Actions

**Situação em 28/12/2026:** a esteira está na `main` e roda no GitHub desde 23/12/2026. Os passos de implantação abaixo ficam como registro.

O curso usa Azure DevOps. Aqui a esteira é GitHub Actions, e o "Bug P1" é uma **issue com o rótulo `P1`**, ligada a uma issue com o rótulo `feature`.

## O que roda e o que bloqueia

| Análise | Quando roda | O que bloqueia o PR |
|---|---|---|
| **SAST** (CodeQL): C#, JavaScript e os próprios workflows | PR, push na `main` e manual | Alerta **novo** crítico ou alto, isto é, que não existe na `main` |
| **SCA**: pacotes NuGet diretos e transitivos dos 5 projetos | PR, push na `main`, todo dia às 06:17 e manual | Vulnerabilidade crítica ou alta sem aceite válido, ou licença fora da lista |
| **DAST** (ZAP): Web e API em um Docker Compose temporário | PR, push na `main` e manual | Alerta de risco **Alto** sem aceite válido (o ZAP não tem nível "crítico") |

- O bloqueio só vale depois de configurar a proteção da `main` (passo 5 abaixo). Antes disso, o check fica vermelho, mas o merge continua possível.
- Se uma análise quebra ou não cobre o alvo, o check falha. Ela nunca passa por falta de resultado.
- Cada execução guarda por 90 dias os artefatos `relatorio-sast-*` (SARIF), `relatorio-sca` (JSON) e `relatorio-dast` (HTML e JSON).

| Arquivo | Para que serve |
|---|---|
| `.github/workflows/seguranca.yml` | A esteira |
| `.github/scripts/` | Leem os relatórios, decidem o bloqueio e abrem as issues |
| `.github/seguranca/riscos-aceitos.json` | Riscos aceitos de SCA e DAST, com prazo |
| `.github/seguranca/licencas.json` | Licenças permitidas e exceções |

## Achados que já existiam

- **SAST:** alerta que já está na `main` vira issue, mas não bloqueia PR. O primeiro PR, com a `main` ainda sem análise, só forma a linha de base e também não bloqueia.
- **SCA e DAST:** valem para tudo, inclusive o que já existia. Um achado grave antigo, ou publicado hoje, **bloqueia todos os PRs** até ser corrigido ou aceito. É a regra do curso: "nenhuma sem mitigação registrada". Por isso, trie os primeiros relatórios **antes** de proteger a `main`.

## Issues P1

- Todo achado crítico ou alto das três análises abre uma issue. Licença recusada só bloqueia, não abre issue.
- Repetir a execução não duplica. Se a issue foi fechada e o achado voltou, ela é reaberta.
- Para ligar à sua Feature, escreva uma linha `Feature: #N` na descrição do PR (a issue N precisa do rótulo `feature`). Sem isso, a esteira cria e usa a issue "Feature: segurança da aplicação (esteira D12)".
- A issue não fecha sozinha: feche ao corrigir ou aceitar.
- O repositório é público: issues, logs e relatórios ficam visíveis. A issue traz só regra, local e link.

## Aceitar um risco

**SCA e DAST:** acrescente um item em `aceites`, no arquivo `riscos-aceitos.json`:

```json
{
  "analise": "sca",
  "id": "GHSA-xxxx-xxxx-xxxx",
  "alvo": "Nome.Do.Pacote",
  "motivo": "Por que não dá para corrigir agora",
  "mitigacao": "O que reduz o risco até lá",
  "papel_aprovador": "arquiteto",
  "feature": 1,
  "registrado_em": "2026-12-23",
  "revisar_ate": "2027-01-23"
}
```

- No DAST, `id` é o número da regra do ZAP e `alvo` é `http://localhost:5000` ou `http://localhost:5500`.
- O prazo máximo é de 90 dias. Vencido, o achado volta a bloquear. Registro incompleto faz o check falhar.
- Quem pode alterar o arquivo pode liberar o próprio PR. Em equipe, exija a revisão do arquiteto (`CODEOWNERS`).

**SAST:** em **Security > Code scanning**, abra o alerta e use **Dismiss alert** com a justificativa. O GitHub não controla prazo: anote a data de revisão na Feature.

## O que você faz, em ordem

1. **Ligar o Dependency graph.** Settings > Advanced Security > Dependency graph > Enable. A consulta à API indica que está desligado; sem ele, o check complementar "Dependency Review" falha. **Não** ligue o "Default setup" do CodeQL: ele conflita com este workflow.
2. **Enviar os arquivos e abrir o PR** para a `main`. Espere todos os checks.
3. **Mesclar e esperar a execução na `main`.** Ela forma a linha de base do SAST e ativa a execução diária.
4. **Triar os primeiros relatórios.** Em Actions > Segurança > execução > Artifacts, baixe e use os prompts SEG-2, SEG-3 e SEG-4. Corrija ou aceite o que for grave.
5. **Proteger a `main`.** Settings > Rules > Rulesets > New ruleset > New branch ruleset:
   - Nome `proteger-main`, **Enforcement status: Active**, lista de bypass vazia.
   - Target branches > Add target > **Include default branch**.
   - Mantenha **Restrict deletions** e **Block force pushes**.
   - **Require a pull request before merging**, com **0** aprovações (você não pode aprovar o próprio PR).
   - **Require status checks to pass** > Add checks, exatamente estes três:
     - `SAST - portão`
     - `SCA - vulnerabilidades e licenças`
     - `DAST - ZAP`
   - **Require code scanning results** > Add tool > **CodeQL**, com Security alerts: **High or higher** e Alerts: **None**.
   - Create. A partir daqui, não há mais push direto na `main`.
6. **Provar o bloqueio**, como abaixo.

**Por que duas travas no SAST:** o job do CodeQL termina verde mesmo com alertas. A regra "Require code scanning results" bloqueia pelo GitHub, mas só quando todas as linhas do alerta estão no diff do PR. O `SAST - portão` compara com a `main` e também abre as issues.

## Prova do bloqueio

Crie uma branch a partir da `main` já protegida (por exemplo, `prova-bloqueio-d12`) e abra um PR com o título "NÃO MESCLAR: prova do D12". Faça um commit por prova e **espere a execução terminar antes de enviar o próximo**: um envio novo cancela a execução em andamento. As provas anteriores continuam vermelhas, porque os commits se acumulam.

**1. SAST.** Crie `ClaudeStore.Api/Endpoints/ProvaSast.cs`. A classe não é registrada, então a rota não existe na aplicação:

```csharp
namespace ClaudeStore.Api.Endpoints;

public static class ProvaSast
{
    public static void Map(WebApplication app) =>
        app.MapGet("/prova-sast", (string arquivo) => File.ReadAllText(arquivo));
}
```

Esperado: `cs/path-injection` (alto), com `SAST - portão` e a regra do CodeQL bloqueando.

**2. SCA.** Em `ClaudeStore.Core/ClaudeStore.Core.csproj`, acrescente:

```xml
<ItemGroup>
  <PackageReference Include="System.Linq.Dynamic.Core" Version="1.2.25" />
</ItemGroup>
```

Esperado: `GHSA-w65q-jcmv-28gj` (crítica) e `GHSA-4cv2-4hjh-77rx` (alta). Para provar a política de licença, tire `"PostgreSQL"` de `licencas.json`: os pacotes `Npgsql` devem ser recusados.

**3. DAST.** Em `ClaudeStore.Web/wwwroot/index.html`, logo depois de `<body>`, acrescente o número de cartão **de teste** abaixo, que é público e não pertence a ninguém:

```html
<p>Prova DAST: 4111111111111111 fim</p>
```

Esperado: regra 10062 do ZAP (PII Disclosure), risco Alto.

**Confira e guarde a evidência:** botão de merge bloqueado, checks vermelhos, issues `P1` ligadas à Feature. Rode de novo ("Re-run all jobs") e veja que nenhuma issue duplica. Depois, **feche o PR sem mesclar**, feche as issues da prova e deixe a branch como está.

## Limitações

- **SAST:** usa `build-mode: none`, que o GitHub oferece para C# e dispensa compilar. A documentação cita só `.cshtml`; o `.razor` aparece no código-fonte do extrator do CodeQL, e a execução de 23/12/2026 extraiu os 21 arquivos `.razor`; a análise C#, porém, registrou erros de compilação (ver `triagem.md`). O Bootstrap copiado em `wwwroot/lib` fica fora.
- **SCA:** não cobre o Bootstrap copiado nem as imagens base do Docker.
- **DAST, login:** o ZAP entra **sem login**. As rotas protegidas recusam (401, ou redirecionamento 302 para uma página de login que não existe), então o que há atrás do login **não é testado**. O próximo passo seria criar um usuário de teste dentro do job.
- **DAST, ambiente:** a "homologação" é temporária, em HTTP e em modo Development, com o banco do próprio Compose. Problemas só de produção (HTTPS, cookies seguros) não aparecem.
- **DAST, regras:** no Web, a varredura é passiva. Na API é ativa, com a política reduzida do ZAP, que não inclui, por exemplo, XSS refletido.
- **ZAP:** a imagem é fixa, mas ele atualiza as próprias regras ao iniciar. Um alerta novo pode surgir sem mudança no código.
- **Execução diária:** em repositório público, o GitHub desliga o agendamento após 60 dias sem atividade.
- **PR de fork ou do Dependabot:** as análises rodam, mas não abrem issues, porque o token só tem leitura.

## Segurança do próprio workflow

- Usa `pull_request`, nunca `pull_request_target`. Nenhum segredo é usado além do token automático.
- Permissão padrão só de leitura. Só o job `Abrir issues P1` escreve issues, e só o CodeQL envia alertas.
- Ações fixadas pelo SHA e imagem do ZAP pelo digest, conferidos em 23/12/2026. A atualização é manual.
- Quem já pode escrever no repositório pode alterar a esteira na própria branch: revise mudanças em `.github/` com atenção.

## Fontes

- [CodeQL: opções de build](https://docs.github.com/en/code-security/reference/code-scanning/codeql/build-options-for-compiled-languages) e [código do extrator de C#](https://github.com/github/codeql/blob/main/csharp/extractor/Semmle.Extraction.CSharp.DependencyFetching/FileProvider.cs)
- [Proteção de merge do Code scanning](https://docs.github.com/en/code-security/concepts/code-scanning/merge-protection)
- [Dependency graph](https://docs.github.com/en/code-security/how-tos/secure-your-supply-chain/secure-your-dependencies/enabling-the-dependency-graph)
- [ZAP baseline](https://www.zaproxy.org/docs/docker/baseline-scan/) e [ZAP API scan](https://www.zaproxy.org/docs/docker/api-scan/)
