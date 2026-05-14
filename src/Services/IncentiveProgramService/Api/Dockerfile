FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["Services/IncentiveProgramService/Api/Api.csproj", "Services/IncentiveProgramService/Api/"]
COPY ["Services/IncentiveProgramService/Application/Application.csproj", "Services/IncentiveProgramService/Application/"]
COPY ["Services/IncentiveProgramService/Domain/Domain.csproj", "Services/IncentiveProgramService/Domain/"]
COPY ["Services/IncentiveProgramService/Infrastructure/Infrastructure.csproj", "Services/IncentiveProgramService/Infrastructure/"]
COPY ["SharedKernel/SharedKernel.csproj", "SharedKernel/"]
RUN dotnet restore "Services/IncentiveProgramService/Api/Api.csproj"
COPY . .
RUN dotnet publish "Services/IncentiveProgramService/Api/Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
EXPOSE 8080
COPY --from=build --chown=appuser:appgroup /app/publish .
USER appuser
ENTRYPOINT ["dotnet", "Api.dll"]
