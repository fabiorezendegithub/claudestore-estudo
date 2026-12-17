# ADR 0001 — Padrão de registro de falha

- **Status:** aceita (17/12/2026)
- **Origem:** decisão E2 da mudança `impedir-exclusao-categoria-com-lancamentos` (`estudo/d6/03-decisoes-do-po.md`)

## Contexto

A API não registra erros hoje: nenhum handler usa `ILogger`, e os `catch` devolvem `ex.Message` ao cliente. O `openspec/config.yaml` exige que logs não exponham dado pessoal (LGPD). Passar a exceção como objeto ao `ILogger` grava `ex.ToString()` sem nenhuma máscara.

## Decisão

Toda falha inesperada que precise de registro passa por uma interface própria de registro de falha (nome sugerido `IFailureLog`), registrada com `AddTransient`. A implementação:

- grava data e hora em UTC, os identificadores necessários (por exemplo, o da categoria) e o identificador numérico do usuário, nunca o e-mail;
- grava o erro completo (mensagem, exceções internas e rastreamento de pilha) com cada endereço de e-mail trocado por `***`, máscara aplicada dentro da implementação;
- escreve pelo `ILogger`, sem passar a exceção como objeto;
- não grava em tabela do banco (o registro precisa funcionar com o banco fora).

## Consequências

- A máscara fica num ponto só e é testável com xUnit puro; os handlers são testados com Moq da interface.
- O destino é o console da API, que se perde quando o contêiner é recriado (H7 em aberto).
- A base legal para guardar o identificador do usuário ainda não foi definida (H8 em aberto).
- Logs do próprio EF Core ficam fora deste padrão e podem conter texto sem máscara (não verificado).
- Outros handlers podem adotar o padrão em mudanças próprias; esta ADR não os altera.

## Condição de revisão

Rever se H7 exigir destino durável (arquivo ou serviço externo), se H8 impedir guardar o identificador do usuário, ou se um segundo handler adotar o padrão e a interface precisar de outros campos.
