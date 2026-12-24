import { openTracking } from './tracking.js'

const route = '/api/logistic/courier'
const session = 'begunok.logistics.courier'
const byId = id => document.getElementById(id)
const labels = { new: 'Новый', processing: 'В работе', ready: 'Готов к доставке', assigned: 'У курьера', delivered: 'Доставлен' }
let token = sessionStorage.getItem(session)
let deliveries = []
let busy = false
let watchId = null
let lastSent = 0
let lastPosition = null
let manualPosition = false
let sendingPosition = Promise.resolve()

function stopPosition() {
  if (watchId === null && !manualPosition) return
  pauseGps()
  manualPosition = false
  lastPosition = null
  byId('share-position').textContent = 'Передавать геопозицию'
  const accessToken = token
  if (accessToken) sendingPosition = sendingPosition.then(() => fetch(route + '/position', {
    method: 'DELETE', headers: { Authorization: 'Bearer ' + accessToken }, keepalive: true
  })).catch(() => {})
}

function pauseGps() {
  if (watchId !== null) navigator.geolocation.clearWatch(watchId)
  watchId = null
}

function openManualPosition() {
  if (!window.L) { notify('Карта не загрузилась. Обновите страницу.'); return }
  const dialog = element('dialog')
  dialog.style.width = 'min(94vw, 680px)'
  const mapPanel = element('div')
  mapPanel.style.height = 'min(45vh, 360px)'
  const status = element('p', 'Нажмите на карту, чтобы поставить точку.')
  status.setAttribute('role', 'status')
  const actions = element('div', null, 'actions')
  const cancel = action('Отмена', () => dialog.close(), true)
  let point
  const save = action('Отправить позицию', async () => {
    save.disabled = cancel.disabled = true
    try {
      pauseGps()
      byId('share-position').textContent = 'Передавать геопозицию'
      await sendingPosition.catch(() => {})
      if (!token) { dialog.close(); return }
      sendingPosition = api(route + '/position?manual=true', 'PUT', point)
      try { await sendingPosition } finally { sendingPosition = Promise.resolve() }
      manualPosition = true
      lastPosition = point
      byId('share-position').textContent = 'Скрыть мою позицию'
      notify('')
      dialog.close()
    } catch (error) {
      status.textContent = error.message
      save.disabled = cancel.disabled = false
    }
  })
  save.disabled = true
  actions.append(cancel, save)
  dialog.append(element('h2', 'Моя тестовая позиция'), status, mapPanel, actions)
  document.body.append(dialog)
  dialog.showModal()

  const center = lastPosition ?? { latitude: 56.4846, longitude: 84.9491 }
  const map = window.L.map(mapPanel).setView([center.latitude, center.longitude], 15)
  map.attributionControl.setPrefix(false)
  window.L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
    maxZoom: 19, attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
  }).addTo(map)
  let marker
  map.on('click', ({ latlng }) => {
    if (cancel.disabled) return
    point = { latitude: Number(latlng.lat.toFixed(6)), longitude: Number(latlng.lng.toFixed(6)) }
    if (marker) marker.setLatLng(latlng)
    else marker = window.L.circleMarker(latlng, { radius: 8, interactive: false }).addTo(map)
    status.textContent = 'Точка: ' + point.latitude.toFixed(6) + ', ' + point.longitude.toFixed(6)
    save.disabled = false
  })
  dialog.addEventListener('cancel', event => { if (cancel.disabled) event.preventDefault() })
  dialog.addEventListener('close', () => { map.remove(); dialog.remove() }, { once: true })
}

function togglePosition() {
  if (watchId !== null || manualPosition) return stopPosition()
  if (!navigator.geolocation) { notify('Геопозиция доступна по HTTPS или на localhost.'); return }
  lastSent = 0
  watchId = navigator.geolocation.watchPosition(async ({ coords }) => {
    if (watchId === null || !token || Date.now() - lastSent < 10000) return
    lastSent = Date.now()
    try {
      const point = { latitude: coords.latitude, longitude: coords.longitude }
      sendingPosition = sendingPosition.catch(() => {}).then(async () => {
        if (watchId === null || !token) return
        await api(route + '/position', 'PUT', point)
        if (watchId !== null) lastPosition = point
      })
      await sendingPosition
    } catch (error) { notify(error.message) }
  }, error => {
    notify(error.code === 1 ? 'Разрешите доступ к геопозиции.' : 'Телефон пока не определил координаты.')
    if (error.code === 1) stopPosition()
  }, { enableHighAccuracy: true, maximumAge: 10000, timeout: 20000 })
  byId('share-position').textContent = 'Остановить передачу'
}

function element(tag, text, className) {
  const node = document.createElement(tag)
  if (text) node.textContent = text
  if (className) node.className = className
  return node
}

function notify(text) {
  byId('message').textContent = text
  byId('message').hidden = !text
}

function showWorkspace(signedIn) {
  byId('login').hidden = signedIn
  byId('workspace').hidden = !signedIn
  byId('logout').hidden = !signedIn
}

function signOut() {
  stopPosition()
  token = null
  deliveries = []
  sessionStorage.removeItem(session)
  byId('deliveries').replaceChildren()
  showWorkspace(false)
}

async function api(url, method = 'GET', body) {
  const headers = {}
  if (token) headers.Authorization = 'Bearer ' + token
  if (body) headers['Content-Type'] = 'application/json'
  const response = await fetch(url, { method, headers, body: body && JSON.stringify(body), cache: 'no-store' })
  if (response.status === 401 && token) {
    signOut()
    throw new Error('Войдите снова.')
  }
  if (response.status === 403) {
    signOut()
    throw new Error('Нужно право «Работа курьером».')
  }
  if (response.status === 204) return
  const data = await response.json().catch(() => null)
  if (!response.ok) throw new Error(data?.message || 'Запрос не выполнен. Проверьте подключение и повторите.')
  return data
}

function action(text, handler, secondary = false) {
  const button = element('button', text, secondary ? 'secondary' : '')
  button.type = 'button'
  button.addEventListener('click', handler)
  return button
}

function transition(delivery, operation, body) {
  return run(async () => {
    await api(route + '/' + delivery.customerId + '/' + delivery.orderId + '/' + operation, 'PUT', body)
    await refresh()
  })
}

function render() {
  const filter = byId('filter').value
  const visible = deliveries.filter(delivery => filter === 'all' || delivery.status === filter)
  const cards = visible.map(delivery => {
    const card = element('article', null, 'card')
    card.append(element('span', labels[delivery.status], 'status ' + delivery.status))
    const orderNumber = 'Заказ ' + delivery.orderId.slice(0, 8).toUpperCase()
    card.append(element('h2', delivery.order.address))
    card.append(element('small', orderNumber))
    const packageDetails = element('details')
    const list = element('ul')
    for (const item of delivery.order.items) list.append(element('li', item.name + ' × ' + item.quantity))
    packageDetails.append(element('summary', 'Состав заказа'), list)
    card.append(packageDetails)
    const actions = element('div', null, 'actions')
    if (delivery.status === 'ready' || delivery.status === 'assigned') actions.append(action('Расстояние и маршрут',
      () => openTracking(() => api(route + '/' + delivery.customerId + '/' + delivery.orderId + '/tracking'))))
    if (delivery.status === 'ready') {
      actions.append(action('Взять доставку', () => transition(delivery, 'claim')))
    }
    if (delivery.status === 'assigned') {
      if (delivery.pickedUpAt) actions.append(action('Доставил', () => transition(delivery, 'complete')))
      else actions.append(action('Забрал заказ', () => transition(delivery, 'pickup')))
    }
    if (delivery.deliveredAt) {
      card.append(element('small', 'Доставлен ' + new Date(delivery.deliveredAt).toLocaleString('ru-RU')))
    }
    if (actions.childElementCount) card.append(actions)
    return card
  })
  byId('deliveries').replaceChildren(...cards)
  byId('empty').hidden = cards.length > 0
}

async function refresh() {
  deliveries = await api(route)
  render()
}

async function startSession() {
  await refresh()
  showWorkspace(true)
}

async function run(operation) {
  if (busy) return
  busy = true
  const buttons = [...document.querySelectorAll('button:not(:disabled)')]
  buttons.forEach(button => { button.disabled = true })
  notify('')
  try { await operation() }
  catch (error) { notify(error instanceof TypeError ? 'Нет связи со стендом. Повторите после подключения.' : error.message) }
  finally {
    busy = false
    buttons.forEach(button => { button.disabled = false })
  }
}

byId('login-form').addEventListener('submit', event => {
  event.preventDefault()
  const form = event.currentTarget
  run(async () => {
    try {
      const sessionResponse = await api('/api/auth/login', 'POST', Object.fromEntries(new FormData(form)))
      token = sessionResponse.accessToken
      await startSession()
      sessionStorage.setItem(session, token)
    } catch (error) {
      signOut()
      throw error
    } finally { form.elements.password.value = '' }
  })
})
byId('logout').addEventListener('click', () => { notify(''); signOut() })
byId('manual-position').addEventListener('click', openManualPosition)
byId('share-position').addEventListener('click', togglePosition)
byId('refresh').addEventListener('click', () => run(refresh))
byId('filter').addEventListener('change', render)
if (token) run(startSession)
if ('serviceWorker' in navigator) {
  navigator.serviceWorker.register('/sw.js').catch(() => {})
}
