# D10: descobertas

| # | Descoberta | Onde | Análise | Ação |
|---|---|---|---|---|
| 1 | O texto da tarefa 8.1 lista "categoria que perdeu o único lançamento" junto dos casos de bloqueio, mas a especificação manda exclusão concluída (200). | `tasks.md`, 8.1 | Imprecisão no texto da tarefa; a especificação prevalece. | O roteiro seguiu a especificação e o resultado foi 200 (`roteiro-8.1-resultado.md`, caso 5). |
| 2 | A matriz `testes.md` associa o cenário "categoria que perdeu o único lançamento" também à 8.2, mas o texto da 8.2 não o cita. | `testes.md`; `tasks.md`, 8.2 | Não há lacuna: o cenário foi executado no roteiro 8.1. | Vale a evidência do caso 5 de `roteiro-8.1-resultado.md`; o roteiro 8.2 não o repetiu. |
| 3 | Sem cookie, o status depende do cabeçalho: **302** (para `/Account/Login`) sem `X-Requested-With`, e **401** (também com `Location`) com `X-Requested-With: XMLHttpRequest`, que é o que a Web envia. | `roteiro-8.3-resultado.md`, casos 1 a 3 | A especificação só exige a recusa, e nas duas formas nada mudou no banco. A nota do D8 (`estudo/d8/05-sessao-expirada-1-5.md`, "a API não devolve 401") vale só para pedidos sem o cabeçalho. Fecha a pendência do D9 sobre o status exato. | Nenhuma no código. |
