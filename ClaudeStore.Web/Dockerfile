FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ClaudeStore.slnx ./
COPY ClaudeStore.Web/ClaudeStore.Web.csproj ClaudeStore.Web/
COPY ClaudeStore.Core/ClaudeStore.Core.csproj ClaudeStore.Core/
RUN dotnet restore ClaudeStore.Web/ClaudeStore.Web.csproj

COPY . .
RUN dotnet publish ClaudeStore.Web/ClaudeStore.Web.csproj -c Release -o /app/publish --no-restore

FROM nginx:1.30.9-alpine AS final
WORKDIR /usr/share/nginx/html
COPY --from=build /app/publish/wwwroot .
COPY ClaudeStore.Web/nginx.conf /etc/nginx/conf.d/default.conf

RUN for f in /usr/share/nginx/html/_framework/blazor.webassembly.*.js; do \
        [ -f "$f" ] && cp "$f" /usr/share/nginx/html/_framework/blazor.webassembly.js && break; \
    done && \
    for f in /usr/share/nginx/html/_framework/dotnet.*.js; do \
        [ -f "$f" ] && cp "$f" /usr/share/nginx/html/_framework/dotnet.js && break; \
    done && \
    for f in /usr/share/nginx/html/_framework/dotnet.native.*.js; do \
        [ -f "$f" ] && cp "$f" /usr/share/nginx/html/_framework/dotnet.native.js && break; \
    done && \
    for f in /usr/share/nginx/html/_framework/dotnet.runtime.*.js; do \
        [ -f "$f" ] && cp "$f" /usr/share/nginx/html/_framework/dotnet.runtime.js && break; \
    done

EXPOSE 80
