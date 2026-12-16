# D5 - Mapa de comandos

Este mapa mostra os comandos do projeto e se cada um foi testado de verdade nesta máquina (Windows).

| Finalidade | Comando | Verificado? | Resultado |
|---|---|---|---|
| Ver a versão do .NET | `dotnet --version` | Sim | `11.0.101`. O projeto mira `net10.0`, então funciona. |
| Instalar/restaurar pacotes | `dotnet restore` | Sim | Concluiu: "Todos os projetos estão atualizados". Avisos de vulnerabilidade NuGet (NU1902/NU1903) em pacotes `10.0.8` do Identity. |
| Compilar | `dotnet build` | Sim | 0 erros, 10 avisos (os mesmos avisos de NuGet). |
| Rodar os testes | `dotnet test` | Sim | 1 aprovado, 0 falhas. |
| Verificar formatação (só checagem) | `dotnet format --verify-no-changes` | Sim | **Falhou** (código de saída 2). Há erros de espaço em branco no `ClaudeStore.Api`, no `ClaudeStore.Core` e no `ClaudeStore.Web` (ex.: `Pages/Identity/Register.Razor.cs`). Nenhum arquivo foi alterado. |
| Ver a versão do OpenSpec | `openspec --version` | Sim, com caminho completo | `2.4.1`. O `openspec` não está no PATH, então usei `C:\nvm4w\nodejs\openspec.cmd`. |
| Validar a mudança do OpenSpec | `openspec validate impedir-exclusao-categoria-com-lancamentos --strict` | Sim, com caminho completo | "Change 'impedir-exclusao-categoria-com-lancamentos' is valid". |
| Rodar a API | `dotnet run --project ClaudeStore.Api` | Não | Não executado. Motivo: precisa de PostgreSQL. A connection string `ConnectionStrings:DefaultConnection` está vazia no `appsettings.json`; sem ela, a API para na inicialização. Para testar, configure via `dotnet user-secrets`. |
| Rodar o Web | `dotnet run --project ClaudeStore.Web` | Não | Não executado. Motivo: o Web chama a API (`BackendUrl`), então a API precisa estar no ar antes. |
| Subir tudo com Docker | `docker compose up --build` | Sim (com `-d`) | Os três containers subiram. Web (http://localhost:5000) e Swagger (http://localhost:5500/swagger) responderam 200; a migration foi aplicada. O log mostra uma recusa de conexão na partida, antes de o PostgreSQL ficar pronto. |
| Parar o Docker | `docker compose down` | Não | Não executado: a aplicação foi deixada no ar. |
