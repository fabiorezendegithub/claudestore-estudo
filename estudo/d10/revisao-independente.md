# D10: revisão independente de código e de segurança (SEG-1)

22/12/2026. Feita por um subagente sem contexto da implementação, só com leitura, sobre `git diff abc4bc5..HEAD`, os deltas e o `design.md`. Não rodou build nem testes.

**Veredito: APROVADO COM RESSALVAS.** 0 bloqueadores, 3 relevantes, 10 melhorias. Não foi encontrado caminho que apague lançamento nem que dê acesso a categoria de outro usuário.

## Relevantes

| # | Achado | Base |
|---|---|---|
| R1 | Duas exclusões simultâneas da mesma categoria vazia: a segunda responde 500 e gera registro de falha indevido (`DbUpdateConcurrencyException`), em vez de "Categoria não encontrada". | inferência |
| R2 | Falha antes do handler sai sem o `Response` padrão e sem registro de falha; em Development pode trazer detalhe técnico. Não há `UseExceptionHandler`. | ausência verificada; efeito inferido |
| R3 | Nenhum teste automático protege a FK `Restrict`: voltar a `Cascade` não quebraria os testes. | verificado |

## Melhorias

M1 custo quadrático da `EmailMask` em texto longo sem delimitador (medido); M2 formas de e-mail que ainda escapam da máscara; M3 `ForeignKeyViolation` não reconhece `23001`; M4 mensagem vazia na tela em 400/409 sem `message`; M5 pedido repetido ao sair e voltar à lista; M6 Web antigo em cache após a implantação; M7 ordem da reversão no `design.md`; M8 testes que provam menos do que o nome diz; M9 captura de tela versionada com dados do navegador; M10 higiene de repositório público, preexistente (tratada fora deste arquivo).

## SEG-1

| Item | Resposta |
|---|---|
| Autenticação em cada operação | sim |
| Autorização no servidor | sim; ponto preexistente: o dono é identificado pelo e-mail |
| Validação de toda entrada | parcial: identificador não numérico fora do escopo |
| Dados pessoais e base legal (LGPD) | parcial: faltam base legal (H8) e prazo (H7), demanda 5 |
| Auditoria em dados de outra pessoa | não se aplica |
| CSRF na exclusão | não explorável pela análise do código; em Production a proteção depende só do CORS |

## Confirmação posterior (M3 e descoberta 6)

Confirmado nas notas oficiais da versão 18 do PostgreSQL (<https://www.postgresql.org/docs/release/18.0/>, seção de migração): a recusa por `RESTRICT` passou a ser informada com o SQLSTATE `23001`, e não `23503`. O `docker-compose.yml` usa a 16, que não é afetada. Numa versão 18, a corrida entre excluir a categoria e criar o lançamento responderia 500 em vez de 409, sem perda de dados.
