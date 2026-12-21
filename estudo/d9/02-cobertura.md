# D9 — Cobertura do código alterado (prompt TEST-4)

Medição local de 21/12/2026. A primeira, com 103 testes (80 de unidade e 23 de contrato), deu 94,8%. A segunda, com 104 testes (mais 1 de contrato para o ramo `23503`), deu 98,7%. A tabela abaixo é a da **segunda**.

```
dotnet test --collect:"XPlat Code Coverage" --results-directory "$env:TEMP\cov-d9"
```

**Base de comparação:** `abc4bc5` (a `main` antes do D8). Um diff contra a `main` atual não mostraria nada, pois ela já contém o D8. **Critério do curso:** cobertura de linhas de 80% ou mais no código novo ou alterado.

**Esteira:** não existe neste repositório (nem `azure-pipelines.yml`, nem `.github`). A medição é local. O curso aceita isso "quando a cópia de estudo tiver esteira"; a medição na esteira fica para quando houver uma.

## Resultado: 76 de 77 linhas executáveis alteradas cobertas (98,7%)

| Arquivo (produção) | Executáveis alteradas | Cobertas | % |
|---|---|---|---|
| `Api/Common/Api/BuilderExtension.cs` | 2 | 2 | 100 |
| `Api/Common/Data/ForeignKeyViolation.cs` | 1 | 1 | 100 |
| `Api/Common/Logging/EmailMask.cs` | 1 | 1 | 100 |
| `Api/Common/Logging/FailureLog.cs` | 6 | 6 | 100 |
| `Api/Data/Mappings/CategoryMapping.cs` | 1 | 1 | 100 |
| `Api/Data/Mappings/TransactionMapping.cs` | 1 | 1 | 100 |
| `Api/Endpoints/Categories/DeleteCategoryEndpoint.cs` | 14 | 14 | 100 |
| `Api/Handlers/CategoryHandler.cs` | 17 | 17 | 100 |
| `Api/Program.cs` | 2 | 1 | 50 |
| `Core/Requests/Categories/DeleteCategoryRequest.cs` | 1 | 1 | 100 |
| `Web/Handlers/CategoryHandler.cs` | 7 | 7 | 100 |
| `Web/Pages/Categories/ListCategories.razor.cs` | 24 | 24 | 100 |
| **Total** | **77** | **76** | **98,7** |

**Não medidos:**
- `IFailureLog.cs`: é só uma interface e não aparece no relatório.
- `ListCategories.razor`: tem 1 linha de marcação alterada e o Coverlet não a mapeia. Foi medido o `.razor.cs`.

**Limite desta medida:** é cobertura de **linha**, e não da qualidade das asserções. Os testes de contrato e de unidade foram conferidos contra os cenários na matriz (`testes.md`).

## Linha sem cobertura (1)

| Onde | Linha | Classificação |
|---|---|---|
| `Program.cs`, `MigrateAsync()` dentro de `if (db.Database.IsRelational())` | 25 | **Código de subida, não vale testar.** O ramo em memória pula a migration de propósito. |

## O que foi fechado na segunda medição

O ramo `catch (DbUpdateException ... 23503)` do `CategoryHandler.DeleteAsync` (linhas 93, 94 e 97), que devolve 409 sem registro de falha, ganhou o teste de contrato `Delete_ViolacaoDeChaveEstrangeiraNaExclusao_Retorna409SemRegistroDeFalha`. O teste simula o `23503` por um interceptador. Ele prova o **efeito** do ramo (409, mensagem de bloqueio, categoria intacta, zero registro de falha), mas **não** a corrida real: o banco em memória não aplica a FK. A prova com o PostgreSQL de verdade fica no roteiro 8.4.
