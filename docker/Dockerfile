# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build

WORKDIR /src

COPY ./WebApplication1/*.csproj ./WebApplication1/

RUN dotnet restore ./WebApplication1/WebApplication1.csproj

COPY ./WebApplication1 ./WebApplication1

WORKDIR /src/WebApplication1

RUN dotnet publish -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview

WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080

EXPOSE 8080

ENTRYPOINT ["dotnet", "WebApplication1.dll"]