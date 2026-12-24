# TrackBuilder для Томска

Локальный прототип пешей маршрутизации. Отдельная команда загружает улицы и тропы OpenStreetMap. HTTP-сервис строит граф при старте и ищет путь алгоритмом A*. Во время запроса к внешнему провайдеру маршрутов не обращается.

Из корня репозитория:

```powershell
./src/BG.BegunOk.Logistic/BG.BegunOk.Logistic.TrackBuilder/download.ps1
./src/BG.BegunOk.Logistic/BG.BegunOk.Logistic.TrackBuilder/download.ps1 -Addresses
docker compose up -d --build track-builder
Invoke-RestMethod http://127.0.0.1:5181/healthz
```

Контрольный маршрут с промежуточной точкой:

```powershell
$body = '{"coordinates":[[84.9491,56.4846],[84.9521,56.4817],[84.9553,56.4758]]}'
Invoke-RestMethod -Method Post http://127.0.0.1:5181/v2/directions/foot-walking/geojson -ContentType application/json -Body $body
```

API принимает две либо три пары `[долгота, широта]`. Ответ содержит линию маршрута, расстояние в метрах и время в секундах отдельно для каждого участка. При трёх точках порядок такой: курьер, склад, клиент. Геокодирование текстовых адресов остаётся в Geo. Geo использует TrackBuilder как источник пеших маршрутов в Docker.

Снимок обновляется вручную повторным запуском `download.ps1` и перезапуском контейнера. Файл хранится в `data/tomsk.json` и не входит в Git. Граф покрывает Томск и ближайшие окрестности в прямоугольнике выгрузки. Прототип привязывает точки к ближайшим вершинам графа в радиусе 220 метров. Время оценочное, без погоды и ожидания у склада. Разметка проходов зависит от полноты открытых данных.

Данные карты © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL. [Документация Overpass QL](https://wiki.openstreetmap.org/wiki/Overpass_API/Overpass_QL).
