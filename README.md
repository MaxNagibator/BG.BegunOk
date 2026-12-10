# Бегунок

Прототип сервиса доставки продуктов. В кабинете можно зарегистрироваться, собрать корзину, указать адрес, оформить заказ с тестовой оплатой и посмотреть историю.

| Проект | Назначение | Локальный адрес |
| --- | --- | --- |
| `BG.BegunOk.Auth.Api` | Регистрация, вход и выпуск JWT на один час | `127.0.0.1:5101` |
| `BG.BegunOk.Orders.Api` | Каталог, оформление и история заказов | `127.0.0.1:5102` |
| `BG.BegunOk.Orders.UserPortal` | Личный кабинет на Vue 3 | `127.0.0.1:5173` |

## Локальный запуск

Запустите Docker Desktop с Linux-контейнерами и выполните из корня репозитория:

```powershell
docker compose up --build -d
```

Откройте [личный кабинет](http://127.0.0.1:5173). Compose запускает PostgreSQL, применяет миграции Liquibase в схеме `public` и затем запускает Auth. Nginx раздаёт Vue и проксирует запросы к обоим API.

```powershell
docker compose ps -a
docker compose logs auth-migrations auth orders portal
docker compose down
```

Контейнер `auth-migrations` завершится с кодом 0 после успешного применения миграций. Обычный `docker compose down` сохраняет пользователей и права в томе `auth-data`. Порты опубликованы только на `127.0.0.1`. Для этого режима в Compose заданы локальные значения пароля PostgreSQL и ключа JWT. Их можно переопределить через `BEGUNOK_DB_PASSWORD` и `BEGUNOK_SIGNING_KEY` в корневом `.env`. Для существующего тома смена пароля в `.env` требует также сменить пароль роли PostgreSQL.

## Структура Auth

| Проект | Ответственность |
| --- | --- |
| `BG.BegunOk.Auth.Business` | Модель аккаунта, регистрация, проверка учётных данных и правила для сотрудников |
| `BG.BegunOk.Auth.Repo` | Хранение аккаунтов и прав в PostgreSQL, миграции Liquibase в `db/` |
| `BG.BegunOk.Auth.Api` | Группы маршрутов Minimal API, JWT, проверка состояния и команда создания сотрудника |

Все проекты входят в решение `BG.BegunOk.slnx`.

## Запуск без Compose

Нужны SDK .NET 11, Node.js 24, PostgreSQL и Liquibase с драйвером PostgreSQL. Команды выполняются из корня репозитория в PowerShell.

Создайте отдельную БД для Auth и примените changelog. Подставьте имя пользователя и пароль для миграций.

```powershell
$env:LIQUIBASE_COMMAND_URL = 'jdbc:postgresql://127.0.0.1:5432/begunok_auth'
$env:LIQUIBASE_COMMAND_USERNAME = '<пользователь миграций>'
$env:LIQUIBASE_COMMAND_PASSWORD = '<пароль>'
liquibase --search-path=src/BG.BegunOk.Auth/BG.BegunOk.Auth.Repo/db --changelog-file=changelog.xml update
```

В первом окне создайте случайный ключ и запустите Auth:

```powershell
$env:ConnectionStrings__Auth = 'Host=127.0.0.1;Database=begunok_auth;Username=<пользователь Auth>;Password=<пароль>'
$env:Auth__SigningKey = [Convert]::ToBase64String([System.Security.Cryptography.RandomNumberGenerator]::GetBytes(32))
$env:Auth__SigningKey
dotnet run --project src/BG.BegunOk.Auth/BG.BegunOk.Auth.Api
```

Во втором окне задайте то же значение ключа и запустите Orders API:

```powershell
$env:Auth__SigningKey = '<значение из первого окна>'
dotnet run --project src/BG.BegunOk.Orders.Api
```

В третьем окне запустите кабинет:

```powershell
cd src/BG.BegunOk.Orders.UserPortal
npm ci
npm run dev
```

Откройте [личный кабинет](http://127.0.0.1:5173). Vite проксирует запросы к обоим API.

У всех трёх проектов есть `GET /healthz`. У портала проверка подтверждает доступность статических файлов.
Правила доступа к БД, ведения SQL-миграций и их применения через Liquibase описаны в [AGENTS.md](AGENTS.md).

## Пользователи и права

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
| `warehouse.manage` | Право сохраняется и передаётся в JWT для будущего сервиса склада |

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

Аккаунты и права сохраняются в PostgreSQL. Заказы живут в памяти Orders API, после его перезапуска история очищается. Корзина и сессия кабинета живут до обновления страницы.
