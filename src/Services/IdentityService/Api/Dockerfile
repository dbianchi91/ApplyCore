FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["Services/IdentityService/Api/Api.csproj", "Services/IdentityService/Api/"]
COPY ["Services/IdentityService/Application/Application.csproj", "Services/IdentityService/Application/"]
COPY ["Services/IdentityService/Domain/Domain.csproj", "Services/IdentityService/Domain/"]
COPY ["Services/IdentityService/Infrastructure/Infrastructure.csproj", "Services/IdentityService/Infrastructure/"]
COPY ["SharedKernel/SharedKernel.csproj", "SharedKernel/"]
RUN dotnet restore "Services/IdentityService/Api/Api.csproj"
COPY . .
RUN dotnet publish "Services/IdentityService/Api/Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
RUN addgroup --system appgroup && adduser --system --ingroup appgroup appuser
USER appuser
EXPOSE 8080
COPY --from=build --chown=appuser:appgroup /app/publish .
ENTRYPOINT ["dotnet", "Api.dll"]
