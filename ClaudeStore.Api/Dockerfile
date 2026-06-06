FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ClaudeStore.slnx ./
COPY ClaudeStore.Api/ClaudeStore.Api.csproj ClaudeStore.Api/
COPY ClaudeStore.Core/ClaudeStore.Core.csproj ClaudeStore.Core/
RUN dotnet restore ClaudeStore.Api/ClaudeStore.Api.csproj

COPY . .
RUN dotnet publish ClaudeStore.Api/ClaudeStore.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:5500
EXPOSE 5500

ENTRYPOINT ["dotnet", "ClaudeStore.Api.dll"]
