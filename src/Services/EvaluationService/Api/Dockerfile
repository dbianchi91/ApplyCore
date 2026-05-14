FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["Services/EvaluationService/Api/Api.csproj", "Services/EvaluationService/Api/"]
COPY ["Services/EvaluationService/Application/Application.csproj", "Services/EvaluationService/Application/"]
COPY ["Services/EvaluationService/Domain/Domain.csproj", "Services/EvaluationService/Domain/"]
COPY ["Services/EvaluationService/Contracts/Contracts.csproj", "Services/EvaluationService/Contracts/"]
COPY ["Services/EvaluationService/Infrastructure/Infrastructure.csproj", "Services/EvaluationService/Infrastructure/"]
COPY ["Services/ApplicationService/Contracts/Contracts.csproj", "Services/ApplicationService/Contracts/"]
COPY ["SharedKernel/SharedKernel.csproj", "SharedKernel/"]
RUN dotnet restore "Services/EvaluationService/Api/Api.csproj"
COPY . .
RUN dotnet publish "Services/EvaluationService/Api/Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
EXPOSE 8080
COPY --from=build --chown=appuser:appgroup /app/publish .
USER appuser
ENTRYPOINT ["dotnet", "Api.dll"]
