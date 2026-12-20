# Кабинет покупателя · Backend

[Открыть демо на Render](https://potok-buyer-portal.onrender.com/) · [Скачать учебный счёт](https://potok-buyer-portal.onrender.com/api/orders/853933/invoice)

После простоя первый запуск может занять около минуты. Счёт учебный, оплачивать его не нужно.

Кабинет показывает заявку, предложения поставщиков и учебный PDF. [Клиент Angular](https://github.com/1WFT1/buyer-portal-frontend) разрабатывается отдельно.

## Учебная заявка № 853933

| Показатель | Значение |
| --- | --- |
| Обработка | Подбираем товары |
| Подобрано | 9 из 10 |
| Предварительный итог | 131 786 ₽ |
| Ожидает подбора | Тройник DN160/110 45°, 4 шт. |
| Счёт DEMO-853933 | Не оплачен |

[Тест учебного сценария](tests/BuyerPortal.UnitTests/TrainingOrderTests.cs) читает [исходные данные](Materials/order.json), пересчитывает каждую подобранную позицию и сверяет итог. Отсутствие предложения представлено значением `null`. При подборе последней позиции сумма может измениться.

## Доменная модель

```mermaid
stateDiagram-v2
    [*] --> Received
    Received --> Matching: Начать подбор
    Matching --> Ready: Опубликовать предложение
    Ready --> Completed: Завершить обработку
    Received --> Cancelled
    Matching --> Cancelled
    Ready --> Cancelled
```

[Order](src/BuyerPortal.Domain/Orders/Order.cs) управляет переходами. Публикация возможна, когда по каждой строке есть решение и подобран хотя бы один товар. Завершение обработки и отмена закрывают заявку.

[OrderItem](src/BuyerPortal.Domain/Orders/OrderItem.cs) сохраняет исходное наименование и количество. Предложение поставщика добавляет артикул, название, цену и при наличии срок отгрузки. Money хранит целые копейки и проверяет переполнение.

[Invoice](src/BuyerPortal.Domain/Orders/Invoice.cs) фиксирует сумму на момент выставления. Счёт можно выдать во время подбора. Последующие предложения меняют итог заявки. Статус оплаты конкретного счёта определяется суммой зарегистрированных платежей. Все данные учебные.

## Проверка

Для полного набора тестов нужны .NET 9 SDK и запущенный Docker с Linux-контейнерами. Testcontainers создаёт отдельную базу PostgreSQL 16 для тестов. При первом запуске Docker загружает недостающие образы. Для запуска только модульных тестов достаточно .NET SDK и команды `dotnet test tests/BuyerPortal.UnitTests`.

```sh
git clone https://github.com/1WFT1/buyer-portal-backend.git
cd buyer-portal-backend
dotnet test BuyerPortal.sln
dotnet run --project src/BuyerPortal.Api --no-launch-profile --urls http://127.0.0.1:5183
```

Доменная библиотека использует только стандартную библиотеку .NET. Локальная версия работает с учебными файлами без авторизации. В Docker Compose используется PostgreSQL 16. Для локального запуска через dotnet без ConnectionStrings__Portal доступен режим чтения файлов. Для проектирования, разработки и тестирования использован OpenAI Codex.

## Прикладные сценарии

[GetOrder](src/BuyerPortal.Application/Orders/GetOrder.cs) возвращает реквизиты, позиции, этап обработки и данные счёта. В DTO цены выражены в рублях через decimal. [DownloadInvoice](src/BuyerPortal.Application/Invoices/DownloadInvoice.cs) запрашивает PDF по проверенной паре номеров заявки и счёта. Интерфейсы чтения определены в Application. [TrainingCatalog](src/BuyerPortal.Infrastructure/TrainingCatalog.cs) реализует их для учебных данных. [API](src/BuyerPortal.Api/Program.cs) связывает зависимости и формирует HTTP-ответы.

- [Заявка](http://127.0.0.1:5183/api/orders/853933)
- [PDF](http://127.0.0.1:5183/api/orders/853933/invoice)

Оба маршрута поддерживают параметр `?scenario=Current`. Переключение создаёт отдельное представление заявки без записи в хранилище.

| Сценарий | Обработка | Счёт |
| --- | --- | --- |
| Received | Заявка принята, все позиции ожидают подбора | Ещё не выставлен |
| Current | Идёт подбор десятой позиции | Доступен для девяти товаров |
| Ready | Для демонстрации десятая позиция отмечена как недоступная | Сумма за девять товаров зафиксирована |
| Paid | Предложение готово | Оплата смоделирована |

Счёт учебный. Состояние Paid показывает независимость оплаты от этапа обработки.

## Ошибки API

[Маршруты заявок](src/BuyerPortal.Api/OrderEndpoints.cs) возвращают ошибки в формате `application/problem+json`. Поле `code` позволяет клиенту выбрать обработчик. Поля `title` и `detail` объясняют причину, а `traceId` связывает ответ с журналом сервера.

| HTTP | Код | Когда возникает |
| --- | --- | --- |
| 400 | invalid_order_number, invalid_scenario | Пустой номер, управляющий символ, неизвестный или повторный сценарий |
| 404 | order_not_found, invoice_not_found, route_not_found | Заявка, счёт или маршрут отсутствуют |
| 405 | method_not_allowed | Метод запроса не поддерживается |
| 500 | internal_error | Непредвиденная ошибка на сервере |
| 503 | service_unavailable | Тайм-аут или временная ошибка базы данных |

Проверить ошибку на запущенном через Compose приложении можно командой `curl -i 'http://127.0.0.1:8080/api/orders/853933?scenario=broken'`.

[Интеграционные тесты](tests/BuyerPortal.IntegrationTests) отправляют HTTP-запросы через WebApplicationFactory. Они проверяют миграцию и повторный запуск с той же базой, выбор сценариев, сохранность данных, выдачу PDF и ошибки API. Для воспроизведения ответов 500 и 503 тестовый хост подменяет IOrderReader.

## Запуск в Docker

В Linux с Docker Compose и OpenSSL выполните команды в новом каталоге. При первом запуске создайте файл .env со случайным паролем. Сохраните его для повторных запусков с тем же томом.

```sh
git clone https://github.com/1WFT1/buyer-portal-backend.git
git clone https://github.com/1WFT1/buyer-portal-frontend.git
cd buyer-portal-backend
umask 077
test -f .env || printf 'POSTGRES_PASSWORD=%s\n' "$(openssl rand -hex 24)" > .env
docker compose up -d --build --wait
docker compose ps
```

В PowerShell 7 можно создать .env перед запуском Compose такой командой.

```powershell
if (!(Test-Path .env)) {
    Set-Content .env ('POSTGRES_PASSWORD=' + [Convert]::ToHexString([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(24)))
}
```

[Кабинет](http://127.0.0.1:8080/) и [API](http://127.0.0.1:8080/api/orders/853933) доступны через Nginx. WEB_PORT в .env меняет порт, FRONTEND_PATH задаёт путь к каталогу клиента. Для публикации на Linux направьте HTTPS-прокси домена на этот локальный порт. PostgreSQL доступен внутри сети Compose, данные сохраняются в томе orders.

## Infrastructure и миграции

[PortalStorage](src/BuyerPortal.Infrastructure/PortalStorage.cs) связывает интерфейсы Application с реализациями EF Core через Npgsql. После проверки готовности PostgreSQL API вызывает MigrateAsync до начала обработки запросов. [InitialPortal](src/BuyerPortal.Infrastructure/Migrations) создаёт таблицы buyers, orders, order_items, supplier_offers и invoices. Номер строки уникален в пределах заявки. Отсутствие предложения сохраняет цену неопределённой.

[TrainingSeed](src/BuyerPortal.Infrastructure/TrainingSeed.cs) под блокировкой миграций проверяет номер заявки и за один SaveChangesAsync записывает покупателя, заявку, позиции, предложения и PDF. Повторный запуск пропускает существующую заявку. Цены хранятся в рублях с точностью numeric(18,2). PDF хранится в bytea и читается отдельным запросом при скачивании.

Проверка данных после запуска и повторного старта API должна показать 10 строк, 9 предложений и сумму 131786.00.

```sh
docker compose exec -T db psql -U portal -d portal -c 'SELECT count(*) AS items, count(unit_price) AS matched, sum(quantity * unit_price) AS total FROM order_items LEFT JOIN supplier_offers USING (order_number, line_number);'
```

Для разработки миграций используйте dotnet-ef 9.0.10. При изменении модели создайте следующую миграцию командой `dotnet ef migrations add MigrationName --project src/BuyerPortal.Infrastructure`. Проверить соответствие модели снимку можно командой `dotnet ef migrations has-pending-model-changes --project src/BuyerPortal.Infrastructure`.

### Публичный HTTPS на VPS

На VPS с Docker Compose клонируйте оба репозитория и создайте .env по инструкции выше. Укажите в нём APP_DOMAIN с именем вашего домена. Направьте DNS-запись A на публичный IPv4 сервера. Если используете AAAA, направьте её на публичный IPv6 того же сервера. Для получения сертификата Caddy нужны доступные извне TCP-порты 80 и 443.

```sh
docker compose -f compose.yaml -f compose.https.yaml up -d --build --wait
docker compose -f compose.yaml -f compose.https.yaml ps
```

Caddy выдаёт HTTPS-сертификат и перенаправляет HTTP на HTTPS. Контейнеры API и PostgreSQL доступны внутри сети Compose. После запуска откройте домен без авторизации, переключите несколько сценариев и скачайте счёт. В исходном состоянии ожидаются 9 из 10 подобранных позиций и сумма 131 786 ₽.

### Публикация на Render

В панели Render создайте Blueprint из репозитория buyer-portal-backend и ветки main. Используйте файл render.yaml в корне. Он создаёт бесплатные Web Service и PostgreSQL 16 в одном регионе. База доступна через внутреннюю сеть Render. Render передаёт параметры подключения сервису при запуске. API применяет миграции и загружает учебную заявку.

Dockerfile.render собирает Angular из закреплённого коммита репозитория buyer-portal-frontend и помещает сборку в wwwroot ASP.NET Core. При обновлении интерфейса укажите новый SHA в FRONTEND_REVISION. На Render один сервис обслуживает страницу, API и PDF по HTTPS.

Проверьте ссылку onrender.com, показанную в панели сервиса. Бесплатный сервис засыпает при простое. Бесплатная база Render доступна 30 дней.
