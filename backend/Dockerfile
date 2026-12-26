FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY src/AbcBusinessManagement.Domain/AbcBusinessManagement.Domain.csproj src/AbcBusinessManagement.Domain/
COPY src/AbcBusinessManagement.Application/AbcBusinessManagement.Application.csproj src/AbcBusinessManagement.Application/
COPY src/AbcBusinessManagement.Infrastructure/AbcBusinessManagement.Infrastructure.csproj src/AbcBusinessManagement.Infrastructure/
COPY src/AbcBusinessManagement.Api/AbcBusinessManagement.Api.csproj src/AbcBusinessManagement.Api/

RUN dotnet restore src/AbcBusinessManagement.Api/AbcBusinessManagement.Api.csproj

COPY src/ src/
RUN dotnet publish src/AbcBusinessManagement.Api/AbcBusinessManagement.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish ./
RUN mkdir -p /app/uploads/contracts && chown -R $APP_UID:$APP_UID /app/uploads

USER $APP_UID
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

ENTRYPOINT ["sh", "-c", "exec dotnet AbcBusinessManagement.Api.dll --urls http://0.0.0.0:${PORT:-8080}"]
