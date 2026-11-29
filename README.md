# Ticketing System – система дистрибуції квитків на заходи

Навчальний проєкт з дисципліни «Розподілені .NET застосунки, веб- та хмарні сервіси» (варіант 19).

* `TicketingSystem.Api` – ASP.NET Core Web API (.NET 10), Swagger, перевірки стану `/health`, `/health/live`, `/health/ready`
* `TicketingSystem.Infrastructure` – EF Core 10 + PostgreSQL (Npgsql), міграції в `Data/Migrations`
* `web/` – статичний клієнт, що працює з API через CORS
* `Dockerfile` – багатоетапне збирання образу API
* `render.yaml` – Blueprint для Render: PostgreSQL, Web Service (Docker) і Static Site

Секрети в репозиторії не зберігаються: рядок підключення Render передає змінною
`ConnectionStrings__DefaultConnection`, ключ адміністратора – `Security__AdminApiKey`.
Міграції застосовуються автоматично під час запуску в середовищі Production.
