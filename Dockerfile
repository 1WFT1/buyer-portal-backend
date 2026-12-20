FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /workspace
COPY src/ src/
COPY Materials/ Materials/
RUN dotnet publish src/BuyerPortal.Api -c Release -o /publish

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /publish .
USER app
ENTRYPOINT ["dotnet", "BuyerPortal.Api.dll"]
