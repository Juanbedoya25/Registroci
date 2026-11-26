# ============================================================================
# DOCKERFILE - PROTOCOLO OFICIAL UTLVTE
# ENTIDAD 4: REGISTRO CIVIL LITE (C# .NET 8 + TYPESCRIPT)
# PUERTO ASIGNADO: 8084
# ============================================================================

# Stage 1: Compilación de C# y TypeScript
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copiar configuración de NuGet y archivo de proyecto para caché de capas
COPY NuGet.Config ./
COPY RegistroCivilLite.csproj ./
RUN dotnet restore RegistroCivilLite.csproj

# Copiar todo el código fuente y publicar (con los JS precompilados de TypeScript)
COPY . .
RUN dotnet publish RegistroCivilLite.csproj -c Release -f net8.0 -o /app/publish /p:UseAppHost=false /p:TypeScriptCompileBlocked=true

# Stage 2: Runtime ASP.NET Core
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

# Puerto oficial del protocolo para Entidad 4
EXPOSE 8084
ENV ASPNETCORE_URLS=http://+:8084
ENV ASPNETCORE_ENVIRONMENT=Production

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "RegistroCivilLite.dll"]
