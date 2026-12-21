# D6 — Demandas separadas

Itens que apareceram durante o design da mudança `impedir-exclusao-categoria-com-lancamentos` e ficaram **fora do escopo** por decisão do PO. Aqui só estão registrados; nenhum foi iniciado. Data: 17/12/2026.

| # | Demanda | Origem | Observação |
|---|---|---|---|
| 1 | Corrigir `Response<T>` e `PagedResponse<T>` para todas as telas (alternativa B2) | Decisão B | `Code` se perde na ida e volta do JSON e `IsSuccess` fica errado nas outras telas. Pede ADR e muda a convenção "qualquer falha do handler vira HTTP 400" do `CLAUDE.md`. Ver `docs/adr/0002-resultado-e-status-http-dos-handlers.md`. |
| 2 | Criar lançamento que falha aparece como sucesso na tela | Mapa de impacto | Consequência do item 1; na corrida com a exclusão de categoria, o erro técnico pode aparecer como texto. Ver `TransactionHandler.CreateAsync`. |
| 3 | Checagem de saúde do container Web | Etapa D5 (Docker) | O healthcheck usa `localhost`, que resolve para IPv6, e o nginx escuta só em IPv4; `127.0.0.1` funciona. A aplicação funciona; só o status fica "unhealthy". Alterar exige confirmação (Dockerfile ou `docker-compose.yml`). |
| 4 | Destino durável do registro de falha (H7) | Decisão E | O PO quer guardar o registro sem prazo, mas o destino atual (console da API) se perde quando o contêiner é recriado. Trocar a implementação de `IFailureLog` por arquivo ou serviço externo; o design não muda. Gravar em tabela do banco foi descartado (decisão E, ADR 0001): falharia com o banco fora. Decisão do PO em 17/12/2026: demanda separada. |
| 5 | Base legal e prazo de guarda do registro de falha (H8, LGPD) | Decisão E | Confirmar com o encarregado de dados a base legal (provável legítimo interesse) e o prazo; "sem prazo" conflita com o princípio da necessidade. Decisão do PO em 17/12/2026: fora desta mudança, tratar depois. |
| 6 | Atualizar pacotes com vulnerabilidade conhecida (NU1902 e NU1903) | Linha de base do D8 | `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.8 (moderada, Api e Tests), `Microsoft.Extensions.Identity.Core` 10.0.8 (alta e moderada, Tests) e `Microsoft.Extensions.Validation` 10.0.8 (alta, Web). Versões corrigidas não verificadas. Fazer em branch própria, com confirmação do usuário para alterar pacotes, `dotnet build`, `dotnet test` e conferência do login com o Docker no ar. Decisão do PO em 18/12/2026: depois do D8 (ou no D12). **Feita em 21/12/2026** na branch `corrige-avisos-nuget`: 7 pacotes `Microsoft.*` de 10.0.8 para 10.0.16 (correção confirmada nas três advisories, GHSA-47j5-f64q-w7xc, GHSA-fq9x-gv3c-8fxr e GHSA-rqwp-67g9-2w53); `dotnet build` sem avisos e 80 testes passando. Conferência com o Docker no ar feita em 21/12/2026: API sobe sem erro ("No migrations were applied"), e criar, listar e excluir categoria vazia funcionaram na tela (HAR: POST 201, GET 200, DELETE 200). |

## Já registrados em outros lugares

- `dotnet format --verify-no-changes` falha (espaços em branco em Api, Core e Web): descrito no `CLAUDE.md`.
- Handlers que devolvem `ex.Message` ao cliente: candidato ao D12 (segurança); não conferido.
