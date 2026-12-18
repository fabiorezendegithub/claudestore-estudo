# D8 — Linha de base

Registrada em 18/12/2026, antes de qualquer alteração de código, na branch `estudo-d8` (criada da `main` em `abc4bc5`).

| Verificação | Resultado |
|---|---|
| `git status -sb` | árvore limpa |
| `dotnet build` | 0 erros; 10 avisos (5 distintos, NU1902 e NU1903, pacotes 10.0.8 de Identity e Validation) |
| `dotnet test` | total 1, bem-sucedido 1, falhou 0 (`DateTimeExtensionsTests`) |
| `.env` na pasta do repositório | não existe (`Test-Path .env` = `False`) |
| Docker Desktop | parado; só será ligado quando uma tarefa precisar |

Os avisos de pacote viraram a demanda 6 em `estudo/d6/04-demandas-separadas.md` (fora do escopo desta mudança).
