FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["Services/NotificationService/Api/Api.csproj", "Services/NotificationService/Api/"]
COPY ["Services/NotificationService/Application/Application.csproj", "Services/NotificationService/Application/"]
COPY ["Services/NotificationService/Domain/Domain.csproj", "Services/NotificationService/Domain/"]
COPY ["Services/NotificationService/Infrastructure/Infrastructure.csproj", "Services/NotificationService/Infrastructure/"]
COPY ["Services/ApplicationService/Contracts/Contracts.csproj", "Services/ApplicationService/Contracts/"]
COPY ["Services/EvaluationService/Contracts/Contracts.csproj", "Services/EvaluationService/Contracts/"]
COPY ["Services/DisbursementService/Contracts/Contracts.csproj", "Services/DisbursementService/Contracts/"]
COPY ["Services/StartupRegistryService/Contracts/Contracts.csproj", "Services/StartupRegistryService/Contracts/"]
RUN dotnet restore "Services/NotificationService/Api/Api.csproj"
COPY . .
RUN dotnet publish "Services/NotificationService/Api/Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
EXPOSE 8080
COPY --from=build --chown=appuser:appgroup /app/publish .
USER appuser
ENTRYPOINT ["dotnet", "Api.dll"]
