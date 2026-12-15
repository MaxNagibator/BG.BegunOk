# Бегунок

Прототип сервиса доставки продуктов. В кабинете можно зарегистрироваться, собрать корзину, указать адрес, оформить заказ с тестовой оплатой и посмотреть историю.

| Проект | Назначение | Локальный адрес |
| --- | --- | --- |
| `BG.BegunOk.Auth.Api` | Регистрация, вход и выпуск JWT на один час | `127.0.0.1:5101` |
| `BG.BegunOk.Customers.Api` | Сохранённые адреса доставки клиентов | `127.0.0.1:5105` |
| `BG.BegunOk.Orders.Api` | Каталог, оформление и история заказов | `127.0.0.1:5102` |
| `BG.BegunOk.Logistic.Api` | Приём и просмотр заказов на доставку | `127.0.0.1:5104` |
| `BG.BegunOk.Orders.UserPortal` | Личный кабинет на Vue 3 | `127.0.0.1:5173` |

## Локальный запуск

Запустите Docker Desktop с Linux-контейнерами и выполните из корня репозитория:

```powershell
docker compose up --build -d
```

Откройте [личный кабинет](http://127.0.0.1:5173). Compose запускает PostgreSQL, применяет миграции Liquibase перед запуском Auth, Orders и Logistic. Nginx раздаёт Vue и проксирует запросы к обоим API.

```powershell
docker compose ps -a
docker compose logs auth-migrations orders-migrations logistic-migrations auth orders logistic portal
docker compose down
```

Контейнер `migrations-auth` завершится с кодом 0 после успешного применения миграций. Обычный `docker compose down` сохраняет пользователей, права, заказы и доставки в томе `auth-data`. Порты опубликованы только на `127.0.0.1`. Для этого режима в Compose заданы локальные значения пароля PostgreSQL, ключа JWT и ключа приёма доставок. Их можно переопределить через `BEGUNOK_DB_PASSWORD`, `BEGUNOK_SIGNING_KEY` и `BEGUNOK_LOGISTIC_KEY` в корневом `.env`. Для существующего тома смена пароля в `.env` требует также сменить пароль роли PostgreSQL.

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

Создайте отдельную БД для Auth и примените changelog. Подставьте имя пользователя и пароль для миграций.

```powershell
$env:LIQUIBASE_COMMAND_URL = 'jdbc:postgresql://127.0.0.1:5432/begunok_auth'
$env:LIQUIBASE_COMMAND_USERNAME = '<пользователь миграций>'
$env:LIQUIBASE_COMMAND_PASSWORD = '<пароль>'
liquibase --search-path=src/BG.BegunOk.Auth/BG.BegunOk.Auth.Repo/db --changelog-file=changelog.xml update
liquibase --search-path=src/BG.BegunOk.Orders/BG.BegunOk.Orders.Repo/db --changelog-file=changelog.xml update
liquibase --search-path=src/BG.BegunOk.Logistic/BG.BegunOk.Logistic.Api/db --changelog-file=changelog.xml update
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
$env:ConnectionStrings__Orders = 'Host=127.0.0.1;Database=begunok_auth;Username=<пользователь Orders>;Password=<пароль>'
$env:Logistic__IngressKey = '<общий ключ Orders и Logistic>'
dotnet run --project src/BG.BegunOk.Orders/BG.BegunOk.Orders.Api
```

В отдельном окне запустите Logistic API с теми же ключами:

```powershell
$env:Auth__SigningKey = '<значение из первого окна>'
$env:ConnectionStrings__Logistic = 'Host=127.0.0.1;Database=begunok_auth;Username=<пользователь Logistic>;Password=<пароль>'
$env:Logistic__IngressKey = '<общий ключ Orders и Logistic>'
dotnet run --project src/BG.BegunOk.Logistic/BG.BegunOk.Logistic.Api
```

В следующем окне запустите кабинет:

```powershell
cd src/BG.BegunOk.Orders.UserPortal
npm ci
npm run dev
```

Откройте [личный кабинет](http://127.0.0.1:5173). Vite проксирует запросы к обоим API.

У сервисов есть `GET /healthz`. У портала проверка подтверждает доступность статических файлов.
Правила доступа к БД, ведения SQL-миграций и их применения через Liquibase описаны в [AGENTS.md](AGENTS.md).

## Пользователи и права

АРМ кладовщика открывается на [127.0.0.1:5174](http://127.0.0.1:5174) после запуска Compose. Войдите сотрудником с правом `warehouse.manage`. В АРМ видны доступные остатки, активные резервы и списания. Приёмка увеличивает остаток выбранного товара.

Кадровое АРМ доступно на [127.0.0.1:5175](http://127.0.0.1:5175). В нём можно создавать учётки сотрудников и менять права на склад и заказы. Права включаются в токен при входе, срок действия токена — один час.

Для локальной проверки обоих АРМ один раз создайте администратора командой:

```powershell
docker compose exec auth dotnet BG.BegunOk.Auth.Api.dll create-local-admin
```

Логин и пароль — `admin`. Используйте эту учётку только в локальном Compose.

При переходе покупателя к оплате склад резервирует позиции на 15 минут. Успешная тестовая оплата переводит резерв в списание. Просроченный резерв возвращается в доступный остаток при следующем обращении к складу. Склад хранит остатки и операции в памяти, поэтому перезапуск возвращает начальные остатки из конфигурации.

Публичная регистрация создаёт покупателя. Для создания сотрудника в запущенном Compose выполните:

```powershell
$env:Auth__EmployeePassword = [System.Net.NetworkCredential]::new('', (Read-Host 'Пароль сотрудника' -AsSecureString)).Password
try {
    docker compose exec -e Auth__EmployeePassword auth dotnet BG.BegunOk.Auth.Api.dll create-employee staff@example.com orders.manage warehouse.manage
} finally {
    Remove-Item Env:Auth__EmployeePassword
}
```

При запуске без Compose используйте ту же команду через проект API с настроенным подключением к БД:

```powershell
# Перед вызовом задайте Auth__EmployeePassword через защищённое окружение.
dotnet run --project src/BG.BegunOk.Auth/BG.BegunOk.Auth.Api -- create-employee staff@example.com orders.manage warehouse.manage
```

Укажите только нужные права. Команда создаёт новый аккаунт с уникальным email. Сотрудник входит через общий `/api/auth/login`. JWT содержит `account_type` и выданные права в `permission`. После изменения прав уже выданный JWT действует до истечения срока.

| Право | Что доступно сейчас |
| --- | --- |
| `orders.manage` | Просмотр всех заказов и смена их статуса через API сотрудников |
| `warehouse.manage` | Просмотр остатков и операций склада, приёмка товаров в АРМ |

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

Сотрудник с правом `orders.manage` может проверить поступившие доставки по адресу `http://127.0.0.1:5104`.

| Метод | Путь |
| --- | --- |
| GET | `/api/staff/deliveries` |
| GET | `/api/staff/deliveries/{customerId}/{orderId}` |

## Базы данных сервисов

Docker Compose запускает один PostgreSQL с отдельной базой для каждого сервиса: begunok_auth, begunok_customers, begunok_orders, begunok_logistic, begunok_warehouse и begunok_staff. Liquibase каждого сервиса подключается к его базе.

Для подключения с хоста используйте 127.0.0.1:28001 и пользователя begunok. Пароль задаёт BEGUNOK_DB_PASSWORD, по умолчанию begunok-local.
