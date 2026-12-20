FROM mcr.microsoft.com/dotnet/sdk:9.0 AS restore
WORKDIR /workspace
COPY src/BuyerPortal.Domain/*.csproj src/BuyerPortal.Domain/
COPY src/BuyerPortal.Application/*.csproj src/BuyerPortal.Application/
COPY src/BuyerPortal.Infrastructure/*.csproj src/BuyerPortal.Infrastructure/
COPY src/BuyerPortal.Api/*.csproj src/BuyerPortal.Api/
RUN dotnet restore src/BuyerPortal.Api -p:RuntimeBuild=true

FROM restore AS build
COPY src/ src/
COPY Materials/ Materials/
RUN dotnet publish src/BuyerPortal.Api --no-restore -p:RuntimeBuild=true -c Release -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /publish .
USER app
ENTRYPOINT ["dotnet", "BuyerPortal.Api.dll"]
