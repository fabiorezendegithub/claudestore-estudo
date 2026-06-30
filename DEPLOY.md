# Deploy gratuito

Este projeto foi preparado para um deploy gratuito usando:

- **Banco PostgreSQL**: Neon ou Supabase
- **API ASP.NET Core**: Render, Azure App Service ou outro host com Docker
- **Web Blazor WebAssembly**: Cloudflare Pages, Netlify ou GitHub Pages

## 1. Banco PostgreSQL

Crie um banco gratuito no Neon ou Supabase e copie a connection string.

Formato esperado pela API:

```text
Host=HOST;Port=5432;Database=DATABASE;Username=USER;Password=PASSWORD;SSL Mode=Require;Trust Server Certificate=true
```

## 2. API

A API usa o `ClaudeStore.Api/Dockerfile` e aplica as migrations automaticamente ao iniciar.

Configure estas variáveis de ambiente no serviço da API:

```text
ASPNETCORE_ENVIRONMENT=Production
ASPNETCORE_URLS=http://+:5500
ConnectionStrings__DefaultConnection=Host=...;Port=5432;Database=...;Username=...;Password=...;SSL Mode=Require;Trust Server Certificate=true
BackendUrl=https://URL-DA-SUA-API
FrontendUrl=https://URL-DO-SEU-FRONTEND
```

No Render, use:

- **Environment**: Docker
- **Dockerfile Path**: `ClaudeStore.Api/Dockerfile`
- **Health Check Path**: `/`

Depois do deploy, teste:

```text
https://URL-DA-SUA-API/
```

A resposta esperada é:

```json
{ "message": "Ok" }
```

## 3. Web Blazor WASM

Publique o projeto Web como site estático.

Build command:

```bash
dotnet publish ClaudeStore.Web/ClaudeStore.Web.csproj -c Release
```

Output directory:

```text
ClaudeStore.Web/bin/Release/net10.0/publish/wwwroot
```

Antes do deploy, o arquivo `ClaudeStore.Web/wwwroot/appsettings.json` precisa apontar para a API publicada:

```json
{
  "BackendUrl": "https://URL-DA-SUA-API"
}
```

Depois que o frontend estiver publicado, volte na API e atualize:

```text
FrontendUrl=https://URL-DO-SEU-FRONTEND
```

## 4. Ordem recomendada

1. Criar banco PostgreSQL gratuito.
2. Publicar a API com as variáveis de ambiente.
3. Testar a rota `/` da API.
4. Atualizar `ClaudeStore.Web/wwwroot/appsettings.json` com a URL da API.
5. Publicar o Web estático.
6. Atualizar `FrontendUrl` na API com a URL final do Web.

## Observações

- Em hospedagens gratuitas, a API pode dormir após alguns minutos sem uso.
- Use HTTPS nas URLs de produção para a autenticação por cookie funcionar entre API e frontend.
- Nunca commite a connection string real do banco.
