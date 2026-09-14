FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["SmartX.Api/SmartX.Api.csproj", "SmartX.Api/"]
COPY ["SmartX.Application/SmartX.Application.csproj", "SmartX.Application/"]
COPY ["SmartX.Domain/SmartX.Domain.csproj", "SmartX.Domain/"]
COPY ["SmartX.Infrastructure/SmartX.Infrastructure.csproj", "SmartX.Infrastructure/"]
RUN dotnet restore "SmartX.Api/SmartX.Api.csproj"
COPY . .
WORKDIR /src/SmartX.Api
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "SmartX.Api.dll"]