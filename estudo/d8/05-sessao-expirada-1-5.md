# D8 — Verificação 1.5: pedido de exclusão com sessão expirada

Registro de 18/12/2026, contra a API no Docker (`http://localhost:5500`), sem conta e sem cookie real. O cookie "inválido" foi um texto qualquer (`invalido`).

| Pedido `DELETE /v1/categories/999` | Primeira resposta | Depois de seguir o redirecionamento (`curl -L`, que mantém o método) |
|---|---|---|
| Sem cookie de sessão | **302** para `/Account/Login?ReturnUrl=%2Fv1%2Fcategories%2F999`, corpo vazio | **404**, corpo vazio (`Content-Length: 0`) |
| Com cookie inválido | **302**, mesmo destino, corpo vazio | não repetido, mesmo caminho |

## Conclusão

- A API **não devolve 401**: devolve 302 para uma página de login que não existe na API (404 sem corpo).
- Para o `CategoryHandler` do Web, a sessão expirada chega como resposta **inesperada** (404 vazio) ou como falha de rede/CORS, conforme o navegador trate o redirecionamento entre origens (Web em `:5000`, API em `:5500`). **Não verificado no navegador**: confirmar na 7.9b (Playwright) e no roteiro manual.
- Consequência para a 6.1: o Web não pode depender de um 401 para detectar sessão expirada; qualquer status fora de 200, 409, 400 e 500 já cai no caminho "resposta inesperada" da decisão D1 e deve mostrar a mensagem genérica de comunicação, sem repetir o pedido.
