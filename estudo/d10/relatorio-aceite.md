# D10: relatório para o aceite do PO

Mudança `impedir-exclusao-categoria-com-lancamentos`. Dados de 22/12/2026, código do commit `7d3d26b`.

## Evidências

| Evidência | Resultado | Onde |
|---|---|---|
| Build | 0 avisos, 0 erros | `teste-final-build-test.txt` |
| Testes de unidade e contrato | 138 de 138 | `teste-final-build-test.txt` |
| Testes de interface (Playwright) | 24 de 24 | `teste-final-e2e.txt` |
| Roteiros manuais 8.1 a 8.5 no Docker | sem falhas | `roteiro-8.*-resultado.md` |
| Matriz cenário → teste | 51 cenários: 49 cobertos, 1 parcial, 1 sem teste | `testes.md` da mudança |
| Cobertura de linhas alteradas (Api, Core, Web, sem migrations, desde `abc4bc5`) | 82 de 83 (98,8%); sem cobertura: `Program.cs:25` | `dotnet test --collect:"XPlat Code Coverage"` |
| Pacotes vulneráveis (SCA simples, 5 projetos) | nenhum | `sca-pacotes.txt` |
| Verificação OpenSpec | 0 CRITICAL; 2 WARNING tratados | diário (D10) |
| Revisão independente com segurança | 0 bloqueadores; R1 e R3 corrigidos, R2 aceito como exceção | `revisao-independente.md` |

## O que não existe

- SAST e DAST não estão configurados (previstos para o D12).
- Não há requisito de desempenho, nem teste de desempenho.
- Não há pipeline de CI.

## Ressalvas para a decisão

1. **Cenário 12 parcial:** a corrida real foi provada no roteiro 8.4, que é manual. O teste automático simula a recusa do banco.
2. **Cenário 42 sem teste:** na falha de comunicação, o pedido não chega ao servidor.
3. **Exceção aceita (R2, demanda 9):** falha antes do handler sai sem o `Response` padrão e sem registro de falha, e em Development pode trazer detalhe técnico. Nesse caso, dois requisitos da especificação não são cumpridos.
4. **Roteiros manuais anteriores às correções:** os roteiros 8.1 a 8.5 rodaram antes das correções da revisão (exclusão simultânea, `23001` e máscara). Depois delas rodaram os testes automáticos e o Playwright.
5. **Não exercitados:** PostgreSQL 18 (o `23001` é simulado) e a exclusão simultânea contra o banco real (a concorrência é simulada).
6. **Máscara de e-mail:** não reconhece endereço codificado (`%40`) e outras formas raras (demanda 10); um padrão incomum (`a@[a@[…`) ainda é lento.
7. **Demandas separadas:** `estudo/d6/04-demandas-separadas.md`. A base legal e o prazo do registro de falha (demanda 5) devem ser resolvidos antes de uso com dados reais de terceiros.

## Decisão do PO

**Aceita com ressalvas**, pelo PO, em 22/12/2026. As ressalvas são as da seção acima. O PO não registrou outro motivo; a recomendação apresentada foi que o prometido está entregue (categoria com lançamento não é excluída, nenhum lançamento é apagado e a tela informa o motivo) e que as ressalvas não põem dados em risco.
