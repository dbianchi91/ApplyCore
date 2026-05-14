FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["Services/DisbursementService/Api/Api.csproj", "Services/DisbursementService/Api/"]
COPY ["Services/DisbursementService/Application/Application.csproj", "Services/DisbursementService/Application/"]
COPY ["Services/DisbursementService/Domain/Domain.csproj", "Services/DisbursementService/Domain/"]
COPY ["Services/DisbursementService/Contracts/Contracts.csproj", "Services/DisbursementService/Contracts/"]
COPY ["Services/DisbursementService/Infrastructure/Infrastructure.csproj", "Services/DisbursementService/Infrastructure/"]
COPY ["Services/EvaluationService/Contracts/Contracts.csproj", "Services/EvaluationService/Contracts/"]
COPY ["SharedKernel/SharedKernel.csproj", "SharedKernel/"]
RUN dotnet restore "Services/DisbursementService/Api/Api.csproj"
COPY . .
RUN dotnet publish "Services/DisbursementService/Api/Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
EXPOSE 8080
COPY --from=build --chown=appuser:appgroup /app/publish .
USER appuser
ENTRYPOINT ["dotnet", "Api.dll"]
