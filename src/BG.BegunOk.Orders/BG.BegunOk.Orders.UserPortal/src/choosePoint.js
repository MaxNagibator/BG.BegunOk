import { makeLayer } from './mapLayers.js'

function node(tag, text) {
  const item = document.createElement(tag)
  if (text) item.textContent = text
  return item
}

export function choosePoint(initial, { title, loadSettings, search, save }) {
  const dialog = node('dialog')
  dialog.className = 'point-dialog'
  const controls = node('div')
  controls.className = 'point-controls'
  const query = node('input')
  query.type = 'search'
  query.placeholder = 'Улица и номер дома'
  query.setAttribute('aria-label', 'Поиск адреса в Томске')
  query.maxLength = 120
  const searchButton = node('button', 'Найти')
  const providers = node('select')
  providers.setAttribute('aria-label', 'Подложка карты')
  providers.append(new Option('OpenStreetMap', 'osm'))
  controls.append(query, searchButton, providers)
  const results = node('ul')
  results.className = 'point-results'
  const status = node('p', 'Найдите адрес или нажмите на карту.')
  status.setAttribute('role', 'status')
  const mapPanel = node('div')
  mapPanel.className = 'point-map'
  const actions = node('div')
  actions.className = 'point-controls'
  const locate = node('button', 'Моя геопозиция')
  const commit = node('button', 'Сохранить точку')
  const cancel = node('button', 'Отмена')
  commit.disabled = !initial
  actions.append(locate, commit, cancel)
  dialog.append(node('h2', title), controls, results, status, mapPanel, actions)
  document.body.append(dialog)
  dialog.showModal()

  let point = initial
  let address
  let layer
  let keys = {}
  let version = 0
  let searchVersion = 0

  function setPoint(latitude, longitude, label = undefined) {
    point = { latitude: Number(latitude.toFixed(6)), longitude: Number(longitude.toFixed(6)) }
    address = label
    commit.disabled = false
    status.textContent = label ?? ('Точка: ' + point.latitude.toFixed(6) + ', ' + point.longitude.toFixed(6))
    layer?.mark(point)
  }

  async function switchMap(provider) {
    const request = ++version
    layer?.destroy()
    layer = null
    const host = node('div')
    host.className = 'point-map-layer'
    mapPanel.replaceChildren(host)
    try {
      const next = await makeLayer(provider, host, point, keys[provider], setPoint)
      if (!next) return
      if (!dialog.open || request !== version) { next.destroy(); return }
      layer = next
      if (point) layer.mark(point)
    } catch (error) {
      if (!dialog.open || request !== version) return
      status.textContent = error.message
      if (provider !== 'osm') {
        providers.value = 'osm'
        switchMap('osm')
      }
    }
  }

  async function find() {
    const text = query.value.trim()
    const request = ++searchVersion
    results.replaceChildren()
    if (text.length < 3) { status.textContent = 'Введите хотя бы три символа адреса.'; return }
    status.textContent = 'Ищем адрес…'
    try {
      const matches = await search(text)
      if (!dialog.open || request !== searchVersion) return
      status.textContent = matches.length ? 'Выберите адрес из списка.' : 'Адрес не найден. Отметьте точку вручную.'
      for (const match of matches) {
        const row = node('li')
        const button = node('button', match.label)
        button.onclick = () => {
          setPoint(match.point.latitude, match.point.longitude, match.label)
          layer?.pan(point)
          query.value = match.label
          results.replaceChildren()
        }
        row.append(button)
        results.append(row)
      }
    } catch {
      if (dialog.open && request === searchVersion)
        status.textContent = 'Поиск временно недоступен. Отметьте точку вручную.'
    }
  }

  providers.onchange = () => switchMap(providers.value)
  searchButton.onclick = find
  query.oninput = () => { searchVersion++; results.replaceChildren() }
  query.onkeydown = event => {
    if (event.key === 'Enter') { event.preventDefault(); find() }
  }
  locate.onclick = () => {
    if (!navigator.geolocation) { status.textContent = 'Геопозиция доступна по HTTPS или на localhost.'; return }
    navigator.geolocation.getCurrentPosition(({ coords }) => {
      if (!dialog.open) return
      setPoint(coords.latitude, coords.longitude)
      layer?.pan(point)
    }, () => { if (dialog.open) status.textContent = 'Геопозиция недоступна. Выберите точку вручную.' })
  }
  commit.onclick = () => {
    if (!point) return
    save(point, address)
    dialog.close()
  }
  cancel.onclick = () => dialog.close()
  dialog.addEventListener('close', () => {
    version++
    searchVersion++
    layer?.destroy()
    dialog.remove()
  }, { once: true })
  switchMap('osm')
  loadSettings().then(settings => {
    if (!dialog.open) return
    keys = settings.mapProviders ?? {}
    for (const [label, provider] of [['Яндекс Карты', 'yandex'], ['2ГИС', 'twoGis']]) {
      const option = new Option(keys[provider] ? label : label + ' — нужен ключ', provider)
      option.disabled = !keys[provider]
      providers.append(option)
    }
  }).catch(() => {})
}
