## Regras Gerais

- Padrão de namespace: `ClaudeStore.Core.<subpasta>` (ex: `ClaudeStore.Core.Models`)
- Multi-usuário: entidades são associadas a usuários via `UserId` (string)
- As classes desta pasta devem ser sempre `sealed`
- Todas as classes dessa pasta dever ter sempre `Id`, `CreatedAtUtc` e `UpdateAtUtc`

## Regras Lista

- Propriedades `List<T>` são inicializadas com `[]`

## Regras DateTime

- Propriedades DateTime são inicializadas com `DateTime.UtcNow`

## Regras de String

- Propriedades string são inicializadas com `string.Empty` em vez de serem deixadas como nullable

## Regras de chaves primárias

- Entidades usam chaves primárias `long` chamadas `Id`

# Regra de Regions

- As chaves primárias devem sempre ficar na region `Keys`
- Demais propriedades devem ficar na region `Properties`
- Propriedades de relacionamento devem ficar na region `Navigation Properties`
- Region devem seguir a seguinte ordem: `Keys`, `Properties`, `Navigation Properties`
- Sempre pular uma linha entre cada region. O que estiver dentro da própria region, não é necessário pular linha
- Apenas propriedades com o nome `Id` devem ficar na region `Keys`. Itens como `CategoryId` devem ficar na region `Navigation Properties`

# Regra de relacionamentos

- Uma transação só pode ter uma categoria.
- Uma categoria pode pertencer a variás transações.
