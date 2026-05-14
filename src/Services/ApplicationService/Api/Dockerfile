FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["Services/ApplicationService/Api/Api.csproj", "Services/ApplicationService/Api/"]
COPY ["Services/ApplicationService/Application/Application.csproj", "Services/ApplicationService/Application/"]
COPY ["Services/ApplicationService/Domain/Domain.csproj", "Services/ApplicationService/Domain/"]
COPY ["Services/ApplicationService/Contracts/Contracts.csproj", "Services/ApplicationService/Contracts/"]
COPY ["Services/ApplicationService/Infrastructure/Infrastructure.csproj", "Services/ApplicationService/Infrastructure/"]
COPY ["Services/EvaluationService/Contracts/Contracts.csproj", "Services/EvaluationService/Contracts/"]
COPY ["Services/DisbursementService/Contracts/Contracts.csproj", "Services/DisbursementService/Contracts/"]
COPY ["SharedKernel/SharedKernel.csproj", "SharedKernel/"]
RUN dotnet restore "Services/ApplicationService/Api/Api.csproj"
COPY . .
RUN dotnet publish "Services/ApplicationService/Api/Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
EXPOSE 8080
COPY --from=build --chown=appuser:appgroup /app/publish .
USER appuser
ENTRYPOINT ["dotnet", "Api.dll"]
