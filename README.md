# Бегунок

Прототип сервиса доставки продуктов. В кабинете можно зарегистрироваться, собрать корзину, указать адрес, оформить заказ с тестовой оплатой и посмотреть историю.

| Проект | Назначение | Локальный адрес |
| --- | --- | --- |
| `BG.BegunOk.Auth.Api` | Регистрация, вход и выпуск JWT на один час | `127.0.0.1:5101` |
| `BG.BegunOk.Customers.Api` | Сохранённые адреса доставки клиентов | `127.0.0.1:5105` |
| `BG.BegunOk.Orders.Api` | Каталог, оформление и история заказов | `127.0.0.1:5102` |
| `BG.BegunOk.Logistic.Api` | Приём и просмотр заказов на доставку | `127.0.0.1:5104` |
| `BG.BegunOk.WareHouse.Api` | Товары, поставщики, движения, остатки и резервы | `127.0.0.1:5103` |
| `BG.BegunOk.Staff.Api` | Карточки сотрудников и управление учётными записями | `127.0.0.1:5106` |
| `BG.BegunOk.Orders.UserPortal` | Личный кабинет на Vue 3 | `127.0.0.1:5173` |

## Локальный запуск

Запустите Docker Desktop с Linux-контейнерами и выполните из корня репозитория:

```powershell
docker compose up --build -d
```

Откройте [личный кабинет](http://127.0.0.1:5173). Compose запускает PostgreSQL, применяет миграции Liquibase перед запуском соответствующих API. Nginx раздаёт фронтенды и проксирует запросы к сервисам.

```powershell
docker compose ps -a
docker compose logs migrations-auth migrations-orders migrations-logistic auth orders logistic portal
docker compose down
```

Контейнер `migrations-auth` завершится с кодом 0 после успешного применения миграций. Обычный `docker compose down` сохраняет пользователей, права, заказы и доставки в томе `auth-data`. Порты опубликованы только на `127.0.0.1`. Для этого режима в Compose заданы локальные значения пароля PostgreSQL, ключа JWT и ключа приёма доставок. Их можно переопределить через `BEGUNOK_DB_PASSWORD`, `BEGUNOK_SIGNING_KEY` и `BEGUNOK_LOGISTIC_KEY` в корневом `.env`. Для существующего тома смена пароля в `.env` требует также сменить пароль роли PostgreSQL.

## Архитектурный стандарт

Склад служит примером для новых сервисов. На нём можно посмотреть организацию слоёв, HTTP-контракты, логирование и интеграционные тесты. Правила работы с репозиторием собраны в [AGENTS.md](AGENTS.md).

### Границы и слои

| Слой | Ответственность и структура |
| --- | --- |
| API | Минимальные API с именованными обработчиками в `Controllers`. Здесь регистрируют маршруты, проверяют права и входные DTO, преобразуют модели в ответы и переводят ошибки в HTTP. DTO группируют по контроллерам внутри `Dto`. |
| BLL | Сценарии приложения и бизнес-правила. Сервисы находятся в `Services`, бизнес-модели — в `Models`. BLL определяет границы транзакций. |
| Repo или DAL | SQL и репозитории по сущностям. Контракты и реализации размещают в `Repositories`, модели хранения — в `Models`. Каждый тип, включая вспомогательные, объявляют как `public` в отдельном одноимённом файле. |

Каждый блок в `src/` имеет своё решение `.slnx` и владеет своей базой и миграциями. Блоки взаимодействуют через HTTP-контракты. Ссылки `ProjectReference` используются внутри блока. Общий код между блоками распространяют через версионируемые внутренние NuGet-пакеты.

При записи BLL открывает транзакцию через `UnitOfWork` и вызывает `Commit` после выполнения сценария. Репозитории внутри одного `UnitOfWork` используют общую транзакцию. Выход из `using` без `Commit` откатывает изменения. Самостоятельные запросы чтения выполняются без явной транзакции. Операция, которая одновременно меняет данные, использует транзакцию. Например, склад возвращает просроченные резервы при расчёте остатков.

### HTTP API и обратная совместимость

- Регистрируйте отдельные CRUD-обработчики для чтения (`GET`), создания (`POST`), обновления (`PUT`) и удаления (`DELETE`). Для частичного изменения используйте отдельный маршрут `PATCH`, как при смене статуса заказа.
- Списки сущностей отдавайте отдельными эндпоинтами. АРМ склада загружает остатки, товары, поставщиков, движения и резервы раздельно.
- Входные DTO имеют суффикс `Request`, выходные — `Response`. Ограничения полей задаются атрибутами DTO. Описания полей и статусов публикуются в OpenAPI. Методы преобразования размещайте в файле соответствующего `Response`.
- Команды BLL без данных в ответе имеют тип `void` или `Task`. На складе ожидаемые отказы выражаются наследниками `BusinessException`. `OnExceptionHandler` сопоставляет тип исключения с HTTP 400, 404 или 409 и возвращает JSON с полем `message`. Ответ 500 содержит общее сообщение.
- Каждый запускаемый сервис предоставляет `GET /healthz` без авторизации. При недоступной критической зависимости API возвращает 503 с кратким ответом. Для статического интерфейса проверка подтверждает раздачу файлов. Склад документирует Bearer-авторизацию защищённых операций в [Swagger UI](http://127.0.0.1:5103/swagger/index.html).

### PostgreSQL и миграции

- Объекты приложения размещаются в схеме `public` каждой базы. Для связанных данных используйте реляционные таблицы, ключи и ограничения. Товар склада имеет GUID и отдельный уникальный артикул. Мягкое удаление использует `is_deleted` и сохраняет историю.
- Код приложения обращается к PostgreSQL через Dapper, ADO.NET или другой инструмент прямого SQL. EF Core допускается для подготовки данных интеграционных тестов.
- SQL-миграции лежат в `db/migrations/` проекта-владельца базы и именуются `YYYYMMdd_hhmm_shortname.sql` по местному времени. Порядок задаётся в `db/changelog.xml`. Compose применяет миграции перед запуском API. В CI/CD соблюдайте тот же порядок.
- Изменения после выкладки оформляйте новой миграцией. Перенос данных проверяйте на базе с существующими записями.

### Логи запросов

API склада пишет структурированные JSON-события `RequestStarted` и `RequestCompleted`. Оба содержат время в UTC, HTTP-метод, путь, пользователя при наличии и `CorrelationId`. Завершающее событие также содержит статус, длительность в миллисекундах и `ErrorId` при ошибке.

Клиент может передать `X-Correlation-ID`. Сервер возвращает принятый идентификатор или генерирует свой. Для HTTP-ошибок `X-Error-ID` в ответе совпадает с `ErrorId` в логе. Состав событий ограничен метаданными запроса и ответа.

### Интеграционные тесты

- Один тестовый файл на контроллер. Swagger и `healthz` проверяются в отдельных файлах. Имена тестовых методов оканчиваются на `Test`.
- Разделяйте **Arrange / Act / Assert** комментариями и пустыми строками. Состояние для Arrange создавайте через клиент тестовой БД. Проверяемый вызов делайте через HTTP-клиент.
- HTTP-клиент разбит на сабклиенты по контроллерам. Их методы принимают `string? correlationId = null` и передают ID с конкретным запросом.
- DTO тестового клиента хранятся в `Clients/Dto` и используют суффиксы `Request` и `Response`. Собственные модели клиента фиксируют имена полей и форму JSON публичного контракта, чтобы тесты обнаруживали нарушение обратной совместимости.
- `fixture.GetDbApi()` создаёт набор данных для сценария склада. Сущности находятся в `DbApi/Entities`, оканчиваются на `TestEntity` и наследуются от `BaseTestEntity`. Методы `With…` возвращают созданную сущность. Набор накапливает сущности и сохраняет весь сценарий одним `SaveAsync`.
- Тесты запускают PostgreSQL через Testcontainers, размещают данные в `tmpfs` и применяют миграции в порядке changelog Liquibase.

```csharp
// Arrange
var dbApi = fixture.GetDbApi();
var product = dbApi.WithProduct(available: 5);
await dbApi.SaveAsync();

// Act
var balances = await fixture.Api.Inventory.GetStockAsync();

// Assert
var balance = Assert.Single(balances, item => item.ProductId == product.Article);
Assert.Equal(5, balance.Available);
```

```powershell
dotnet test src/BG.BegunOk.WareHouse/BG.BegunOk.WareHouse.slnx
```

### Оформление кода и файлов

- XML-комментарий `<summary>` занимает три строки. Открывающий тег, короткое описание и закрывающий тег размещайте на отдельных строках с `///`. Для методов используйте тела в фигурных скобках, для endpoint-обработчиков — именованные методы.
- Новые и изменяемые текстовые файлы сохраняйте в UTF-8 с BOM и CRLF по умолчанию. Исключения по окончаниям строк заданы в [`.editorconfig`](.editorconfig) и [`.gitattributes`](.gitattributes). UTF-8 без BOM используют файлы с shebang, JSON, shell-скрипты, файлы `.conf`, Dockerfile и его варианты, а также `.dockerignore`, `.gitignore`, `.gitattributes` и `.editorconfig`.
- Pre-commit исправляет BOM в подготовленной версии файла и сохраняет незастейдженные правки. Используйте короткие названия веток по задаче.

## Структура Auth

| Проект | Ответственность |
| --- | --- |
| `BG.BegunOk.Auth.Business` | Модель аккаунта, регистрация, проверка учётных данных и правила для сотрудников |
| `BG.BegunOk.Auth.Repo` | Хранение аккаунтов и прав в PostgreSQL, миграции Liquibase в `db/` |
| `BG.BegunOk.Auth.Api` | Группы маршрутов Minimal API, JWT, проверка состояния и команда создания сотрудника |
| `BG.BegunOk.Customers.Api` | Сохранённые адреса доставки клиентов | `127.0.0.1:5105` |

У каждого блока своё решение `.slnx` в соответствующей папке в `src/`. Например, решение склада находится в `src/BG.BegunOk.WareHouse/BG.BegunOk.WareHouse.slnx`.

## Запуск без Compose

Нужны SDK .NET 11, Node.js 24, PostgreSQL и Liquibase с драйвером PostgreSQL. Команды выполняются из корня репозитория в PowerShell.

Создайте отдельные базы для Auth, Orders и Logistic. Подставьте имя пользователя и пароль для миграций.

```powershell
$env:LIQUIBASE_COMMAND_URL = 'jdbc:postgresql://127.0.0.1:5432/begunok_auth'
$env:LIQUIBASE_COMMAND_USERNAME = '<пользователь миграций>'
$env:LIQUIBASE_COMMAND_PASSWORD = '<пароль>'
liquibase --search-path=src/BG.BegunOk.Auth/BG.BegunOk.Auth.Repo/db --changelog-file=changelog.xml update
$env:LIQUIBASE_COMMAND_URL = 'jdbc:postgresql://127.0.0.1:5432/begunok_orders'
liquibase --search-path=src/BG.BegunOk.Orders/BG.BegunOk.Orders.Repo/db --changelog-file=changelog.xml update
$env:LIQUIBASE_COMMAND_URL = 'jdbc:postgresql://127.0.0.1:5432/begunok_logistic'
liquibase --search-path=src/BG.BegunOk.Logistic/BG.BegunOk.Logistic.Repo/db --changelog-file=changelog.xml update
```

В первом окне создайте случайный ключ и запустите Auth:

```powershell
$env:ConnectionStrings__Auth = 'Host=127.0.0.1;Database=begunok_auth;Username=<пользователь Auth>;Password=<пароль>'
$env:Auth__SigningKey = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
$env:Auth__SigningKey
dotnet run --project src/BG.BegunOk.Auth/BG.BegunOk.Auth.Api
```

Во втором окне задайте тот же ключ JWT, строку подключения и ключ приёма доставок. Запустите Orders API:

```powershell
$env:Auth__SigningKey = '<значение из первого окна>'
$env:ConnectionStrings__Orders = 'Host=127.0.0.1;Database=begunok_orders;Username=<пользователь Orders>;Password=<пароль>'
$env:Logistic__IngressKey = '<общий ключ Orders и Logistic>'
dotnet run --project src/BG.BegunOk.Orders/BG.BegunOk.Orders.Api
```

В отдельном окне запустите Logistic API с теми же ключами:

```powershell
$env:Auth__SigningKey = '<значение из первого окна>'
$env:ConnectionStrings__Logistic = 'Host=127.0.0.1;Database=begunok_logistic;Username=<пользователь Logistic>;Password=<пароль>'
$env:Logistic__IngressKey = '<общий ключ Orders и Logistic>'
dotnet run --project src/BG.BegunOk.Logistic/BG.BegunOk.Logistic.Api
```

В следующем окне запустите кабинет:

```powershell
cd src/BG.BegunOk.Orders/BG.BegunOk.Orders.UserPortal
npm ci
npm run dev
```

Откройте [личный кабинет](http://127.0.0.1:5173). Vite проксирует запросы к обоим API.

У сервисов есть `GET /healthz`. У портала проверка подтверждает доступность статических файлов.
Правила доступа к БД, ведения SQL-миграций и их применения через Liquibase описаны в [AGENTS.md](AGENTS.md).

## Пользователи и права

АРМ заказов на Blazor доступно на [127.0.0.1:5176](http://127.0.0.1:5176). Сотрудник с правом `orders.catalog.manage` может добавлять товары, редактировать цены и удалять позиции из покупательского каталога. АРМ и интеграционные тесты используют отдельный проект `BG.BegunOk.Orders.ApiClient`.

Liquibase переносит восемь исходных товаров в `public.catalog_products` с сохранением идентификаторов. Связь со складом идёт по уникальному артикулу, в том числе по штрихкоду, если он используется как артикул. При создании и изменении Orders записывает версию карточки в `public.catalog_outbox` в той же операции, что и изменение каталога. Склад создаёт или обновляет карточку по артикулу и применяет только более новые версии. Ключ внутреннего API задаётся через `BEGUNOK_CATALOG_KEY` в Compose. Цена хранится в заказах. Удаление скрывает позицию в каталоге и сохраняет карточку и остатки склада.

АРМ кладовщика открывается на [127.0.0.1:5174](http://127.0.0.1:5174) после запуска Compose. Войдите сотрудником с правом `warehouse.manage`. В АРМ доступны остатки, резервы, списания, карточки товаров и поставщиков, а также журнал погрузки и разгрузки.

Право `orders.catalog.manage` назначается отдельно через кадровое АРМ. После назначения сотруднику нужно заново войти, чтобы получить токен с новым правом.

Кадровое АРМ доступно на [127.0.0.1:5175](http://127.0.0.1:5175). В нём можно создавать учётки сотрудников и менять права на склад и заказы. Права включаются в токен при входе, срок действия токена — один час.

Для локальной проверки АРМ один раз создайте администратора командой:

```powershell
docker compose exec auth dotnet BG.BegunOk.Auth.Api.dll create-local-admin
```

Логин и пароль — `admin`. Используйте эту учётку только в локальном Compose.

При переходе покупателя к оплате склад резервирует позиции на 15 минут. Успешная тестовая оплата переводит резерв в списание. Просроченный резерв возвращается в доступный остаток при следующем обращении к складу. Карточки, остатки, резервы и складские движения сохраняются в PostgreSQL между перезапусками.

Публичная регистрация создаёт покупателя. Для создания сотрудника в запущенном Compose выполните:

```powershell
$env:Auth__EmployeePassword = [System.Net.NetworkCredential]::new('', (Read-Host 'Пароль сотрудника' -AsSecureString)).Password
try {
    docker compose exec -e Auth__EmployeePassword auth dotnet BG.BegunOk.Auth.Api.dll create-employee staff@example.com orders.manage orders.catalog.manage warehouse.manage
} finally {
    Remove-Item Env:Auth__EmployeePassword
}
```

При запуске без Compose используйте ту же команду через проект API с настроенным подключением к БД:

```powershell
# Перед вызовом задайте Auth__EmployeePassword через защищённое окружение.
dotnet run --project src/BG.BegunOk.Auth/BG.BegunOk.Auth.Api -- create-employee staff@example.com orders.manage orders.catalog.manage warehouse.manage
```

Укажите только нужные права. Команда создаёт новый аккаунт с уникальным email. Сотрудник входит через общий `/api/auth/login`. JWT содержит `account_type` и выданные права в `permission`. После изменения прав уже выданный JWT действует до истечения срока.

| Право | Что доступно сейчас |
| --- | --- |
| `orders.manage` | Просмотр всех заказов и смена их статуса через API сотрудников |
| `orders.catalog.manage` | Управление товарами и ценами каталога заказов |
| `warehouse.manage` | Управление карточками склада, погрузка, разгрузка и просмотр остатков |

## API

| Метод | Путь | Данные |
| --- | --- | --- |
| POST | `/api/auth/register` | `email`, `password` |
| POST | `/api/auth/login` | `email`, `password` |
| GET | `/api/catalog` | Открытый каталог |
| POST | `/api/orders` | JWT и тело с `requestId` (UUID), `address` и массивом `items` с полями `productId`, `quantity` |
| GET | `/api/orders` | JWT, возвращает заказы владельца токена |
| GET | `/api/orders/{id}` | JWT, возвращает заказ владельца токена |
| GET | `/api/staff/orders` | JWT сотрудника с `orders.manage`, возвращает заказы всех покупателей |
| GET | `/api/staff/orders/{customerId}/{id}` | JWT сотрудника с `orders.manage`, возвращает заказ |
| PATCH | `/api/staff/orders/{customerId}/{id}/status` | JWT сотрудника с `orders.manage`, тело с `status` |

Токен передаётся в заголовке `Authorization: Bearer <accessToken>`. Сервер берёт цены из каталога. Повтор оформления с тем же `requestId` и теми же данными возвращает уже созданный заказ. Псевдооплата сразу выставляет `paymentStatus: paid`; карточные данные не запрашиваются.

Допустимые статусы заказа — `accepted`, `assembling`, `out_for_delivery`, `delivered` и `cancelled`. Отмена меняет статус заказа, псевдооплата остаётся в истории.

Аккаунты и права сохраняются в PostgreSQL. Заказы, очередь отправки и принятые доставки сохраняются в PostgreSQL. Корзина и сессия кабинета живут до обновления страницы.

## Передача заказов в логистику

После подтверждения списания складом Orders API сохраняет заказ и запись outbox одной транзакцией. Фоновый обработчик отправляет адрес и позиции заказа в Logistic API. При сбое он повторяет попытку через 30 секунд. Logistic API принимает заказ по паре `customerId` и `orderId`. Повторная отправка сохраняет одну доставку. Внутренний запрос использует заголовок `X-Logistic-Key`.

Диспетчерская логистики доступна на [5177](http://127.0.0.1:5177/) с правом `logistic.manage`. Заявки поступают из Orders через существующий outbox. Диспетчер берёт заявку в работу, отмечает готовность и при необходимости выбирает действующего курьера.

PWA курьера доступно на [5178](http://127.0.0.1:5178/) с правом `logistic.courier`. Курьер видит готовые заявки и свои доставки, забирает заявку из очереди или получает её от диспетчера и завершает кнопкой «Доставил». Права назначаются в кадровом АРМ. После назначения нужно войти заново. PWA кеширует оболочку, а адреса, состав заказов и операции требуют подключения к API. Статус доставки хранится в логистике.

Сотрудник с правом `orders.manage` может проверить поступившие доставки по адресу `http://127.0.0.1:5104`.

| Метод | Путь |
| --- | --- |
| GET | `/api/staff/deliveries` |
| GET | `/api/staff/deliveries/{customerId}/{orderId}` |

## Базы данных сервисов

Docker Compose запускает один PostgreSQL с отдельной базой для каждого сервиса: begunok_auth, begunok_customers, begunok_orders, begunok_logistic, begunok_warehouse и begunok_staff. Liquibase каждого сервиса подключается к его базе.

Для подключения с хоста используйте 127.0.0.1:28001 и пользователя begunok. Пароль задаёт BEGUNOK_DB_PASSWORD, по умолчанию begunok-local.
