# Proposal

## Why

Hoje o ClaudeStore aceita criar ou editar uma transação com um `CategoryId` que não existe ou que pertence a outro usuário. A falha só aparece no banco e volta ao usuário como erro 500 com a mensagem da exceção, o que expõe detalhe interno e não diz o que corrigir. A transação deve ser recusada com uma resposta clara, antes de qualquer gravação.

## What Changes

- Criar uma transação passa a exigir que a categoria informada exista e pertença ao usuário autenticado.
- Editar uma transação passa a exigir a mesma condição para a categoria informada.
- Quando a categoria não atende, a transação não é criada nem alterada, e a resposta informa "Categoria não encontrada".
- Categoria inexistente e categoria de outro usuário recebem a mesma resposta, para não revelar que a categoria de outra pessoa existe.

Fora do escopo: cadastro de categorias, relatórios, valor e sinal da transação, filtro por período, conversão do status HTTP dos endpoints.

## Capabilities

### New Capabilities
- `transacoes/categoria-da-transacao`: regra de que toda transação criada ou editada pertence a uma categoria existente do próprio usuário, e a resposta quando isso não ocorre.

### Modified Capabilities
<!-- Nenhuma. O projeto ainda não tem especificação vigente em openspec/specs/. -->

## Impact

- Código: `ClaudeStore.Api/Handlers/TransactionHandler.cs`, métodos `CreateAsync` e `UpdateAsync`.
- API: as rotas `POST` e `PUT` de transações passam a recusar categoria inválida, com o mesmo formato de resposta já usado (`Response<Transaction?>`).
- Dados e dependências: nenhuma migração e nenhum pacote novo.
- Testes: o projeto não tem projeto de teste. Os cenários da especificação ficam escritos para serem automatizados no D9.

## Suposições a confirmar na revisão

1. O código de resposta para categoria inválida é 404, com a mesma mensagem usada em `CategoryHandler`. O endpoint hoje converte qualquer falha em HTTP 400, e essa conversão não muda nesta mudança.
2. Uma transação que já existe com categoria válida e é editada sem trocar de categoria continua funcionando como hoje.
3. Se a categoria de uma transação existente for removida, o banco apaga a transação em cascata. Esse comportamento não muda aqui.
