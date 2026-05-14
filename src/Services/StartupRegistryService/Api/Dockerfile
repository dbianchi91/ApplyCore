FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["Services/StartupRegistryService/Api/Api.csproj", "Services/StartupRegistryService/Api/"]
COPY ["Services/StartupRegistryService/Application/Application.csproj", "Services/StartupRegistryService/Application/"]
COPY ["Services/StartupRegistryService/Domain/Domain.csproj", "Services/StartupRegistryService/Domain/"]
COPY ["Services/StartupRegistryService/Contracts/Contracts.csproj", "Services/StartupRegistryService/Contracts/"]
COPY ["Services/StartupRegistryService/Infrastructure/Infrastructure.csproj", "Services/StartupRegistryService/Infrastructure/"]
COPY ["SharedKernel/SharedKernel.csproj", "SharedKernel/"]
RUN dotnet restore "Services/StartupRegistryService/Api/Api.csproj"
COPY . .
RUN dotnet publish "Services/StartupRegistryService/Api/Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
EXPOSE 8080
COPY --from=build --chown=appuser:appgroup /app/publish .
USER appuser
ENTRYPOINT ["dotnet", "Api.dll"]
