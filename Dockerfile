# Багатоетапне збирання образу TicketingSystem.Api для Render (Runtime: Docker)
# ---------- Етап 1: збирання (SDK) ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Спочатку лише файли проєктів: шар із відновленими пакетами кешується,
# поки не змінюються залежності
COPY TicketingSystem.Domain/TicketingSystem.Domain.csproj TicketingSystem.Domain/
COPY TicketingSystem.Infrastructure/TicketingSystem.Infrastructure.csproj TicketingSystem.Infrastructure/
COPY TicketingSystem.Services/TicketingSystem.Services.csproj TicketingSystem.Services/
COPY TicketingSystem.Api/TicketingSystem.Api.csproj TicketingSystem.Api/
RUN dotnet restore TicketingSystem.Api/TicketingSystem.Api.csproj

COPY TicketingSystem.Domain/ TicketingSystem.Domain/
COPY TicketingSystem.Infrastructure/ TicketingSystem.Infrastructure/
COPY TicketingSystem.Services/ TicketingSystem.Services/
COPY TicketingSystem.Api/ TicketingSystem.Api/
RUN dotnet publish TicketingSystem.Api/TicketingSystem.Api.csproj \
    -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- Етап 2: виконання (лише ASP.NET Core runtime) ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Лише несекретні значення за замовчуванням. Рядок підключення і ключ адміністратора
# Render передає змінними середовища; ASPNETCORE_URLS задає порт, який слухає застосунок
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS= \
    ASPNETCORE_URLS=http://0.0.0.0:10000 \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true

COPY --from=build /app/publish .

# Непривілейований користувач з базового образу .NET
USER $APP_UID
EXPOSE 10000
ENTRYPOINT ["dotnet", "TicketingSystem.Api.dll"]
