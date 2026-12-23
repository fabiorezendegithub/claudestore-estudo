# Design

## Context

`TransactionHandler.CreateAsync` e `UpdateAsync` gravam o `CategoryId` recebido sem conferi-lo. Uma categoria inválida só falha na chave estrangeira do banco, cai no `catch` genérico e volta como código 500 com `ex.Message`. Os handlers já seguem o padrão de buscar sempre filtrando por `Id` e `UserId`, e `CategoryHandler` já usa a resposta 404 "Categoria não encontrada". Os endpoints de transação convertem qualquer falha em HTTP 400. Motivação e escopo em proposal.md.

## Goals / Non-Goals

**Goals:**
- Recusar categoria inexistente ou de outro usuário na criação e na edição, antes de gravar.
- Reaproveitar o padrão de resposta e a mensagem que já existem.

**Non-Goals:**
- Mudar o status HTTP dos endpoints (continua 400 para qualquer falha).
- Criar projeto de testes ou mexer em categorias, relatórios, valor e sinal da transação.

## Decisions

1. **Consulta de existência no próprio handler, em método privado reaproveitado por `CreateAsync` e `UpdateAsync`.**
   Uma consulta `AnyAsync` por `Id` e `UserId`, sem rastreamento. Alternativas: (a) validar na camada de request, descartada porque a request não tem acesso ao banco nem ao usuário; (b) deixar o banco recusar e traduzir a exceção de chave estrangeira, descartada por não distinguir categoria de outro usuário (a chave existe) e por depender de mensagem do provedor.
2. **Mesma resposta para inexistente e de outro usuário** (404 e "Categoria não encontrada"), o que sai direto do filtro por `UserId` e evita revelar categorias alheias.
3. **Ordem na edição:** primeiro a transação (404 "Transação não encontrada", como hoje), depois a categoria. Assim o comportamento atual de transação inexistente não muda. Na criação, a categoria é validada antes da inversão de sinal do valor.
4. **Código no corpo da resposta, status HTTP inalterado.** O endpoint continua devolvendo 400 com o corpo `Response` de código 404, igual ao que `CategoryHandler` já faz hoje para categoria não encontrada.

## Risks / Trade-offs

- [Uma consulta a mais por criação e por edição] → Aceito: é uma busca por chave primária e usuário, e o volume de uma conta pessoal é baixo.
- [Corrida: a categoria é removida entre a consulta e a gravação] → A chave estrangeira ainda recusa, e o `catch` atual devolve 500. Fica como está, porque o cenário é raro e fora do escopo.
- [Sem testes automatizados no projeto] → A verificação desta mudança é `dotnet build` e conferência dos cenários contra o código. Os cenários estão escritos para virar testes no D9.
- [Status HTTP 400 com código 404 no corpo é inconsistente] → Já existe hoje em todo o projeto. Corrigir isso é outra mudança.

## Migration Plan

Sem migração de dados nem de esquema. Reverter é desfazer o commit. Clientes que já enviam categoria válida não percebem diferença.
