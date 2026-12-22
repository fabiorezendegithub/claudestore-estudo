# ADR 0002 — Resultado e status HTTP dos handlers

- **Status:** aceita no Gate 2 da mudança de origem, aprovado pelo PO em 18/12/2026 (`study-log.md`, D6); proposta em 17/12/2026; com pendência (B2)
- **Origem:** decisões B1 e C1 da mudança `impedir-exclusao-categoria-com-lancamentos` (`estudo/d6/03-decisoes-do-po.md`)

## Contexto

- Convenção atual (`CLAUDE.md`): qualquer falha do handler vira HTTP 400 (`BadRequest`).
- `Response<T>.Code` só tem getter e o construtor `[JsonConstructor]` fixa o código padrão; `PagedResponse<T>` tem o mesmo problema. No Web, o `Code` se perde e `IsSuccess` é sempre verdadeiro. Telas que usam `ReadFromJsonAsync` tratam erro como sucesso (exemplo: criar lançamento).
- A exclusão de categoria precisa distinguir 200, 409, 400 e 500.

## Decisão

- **Por enquanto, por endpoint:** um endpoint que precise de status além de 200 e 400 traduz o `Code` do `Response` por um `switch` explícito e testado. Primeiro caso: exclusão de categoria (200, 409, 400, 500). Os demais endpoints seguem a convenção do 400.
- **No Web, por método:** o handler que precisa do resultado usa o status HTTP da resposta, e não o `Code` do corpo. `Response<T>` e `PagedResponse<T>` não mudam.
- Nenhuma resposta leva texto de exceção nos endpoints que adotarem este padrão.

## Consequências

- O `CLAUDE.md` passa a registrar a exceção da exclusão de categoria à convenção do 400.
- **Pendência (B2):** corrigir `Response<T>` e `PagedResponse<T>` para que o `Code` sobreviva ao JSON em todas as telas. Muda o comportamento de todas as telas que leem `IsSuccess`; exige mudança OpenSpec própria, com revisão e teste de cada tela.
- Até B2, as outras telas continuam tratando falha como sucesso, e o texto de exceção dos outros handlers continua exposto (demanda separada).

## Alternativas descartadas

Ver `design.md`, decisões B e C. Corrigir `Response<T>` e `PagedResponse<T>` para todas as telas agora (B2): muda todas as telas que leem `IsSuccess`; fica como pendência. Enum de resultado novo no Core (C2): muda `ICategoryHandler`, implementado por Api e Web.

## Condição de revisão

Rever quando B2 for aprovada, quando outro endpoint precisar de 409 ou 500, ou quando se decidir por um padrão único de resultado (por exemplo, um enum no Core) para todos os handlers.
