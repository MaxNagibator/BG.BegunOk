import { choosePoint } from './choosePoint.js'
import { openTracking } from './tracking.js'

const route = '/api/logistic/dispatch'
const session = 'begunok.logistics.dispatch'
const byId = id => document.getElementById(id)
const finishedStatuses = new Set(['delivered', 'cancelled', 'canceled', 'completed', 'closed', 'failed', 'returned'])
const labels = { new: 'Новый', processing: 'В работе', ready: 'Готов к доставке', assigned: 'У курьера', delivered: 'Доставлен' }
let token = localStorage.getItem(session)
let employeeId = null
let deliveries = []
let couriers = []
let busy = false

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
  token = null
  employeeId = null
  deliveries = []
  couriers = []
  localStorage.removeItem(session)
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
    throw new Error('Нужно право «Диспетчеризация доставок».')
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

async function showHistory(delivery, list) {
  const path = route + '/' + delivery.customerId + '/' + delivery.orderId + '/history'
  try {
    const history = await api(path)
    list.replaceChildren(...history.map(entry => {
      const row = element('li')
      const stage = labels[entry.status] || entry.status
      const time = new Date(entry.occurredAt).toLocaleString('ru-RU')
      row.append(element('strong', time + ' · ' + stage))
      const people = [
        ['Исполнитель', entry.actorId], ['Менеджер', entry.managerId],
        ['Сборщик', entry.pickerId], ['Курьер', entry.courierId],
      ]
      for (const [label, id] of people) {
        if (id) row.append(element('small', label + ': ' + id))
      }
      if (entry.isImported) row.append(element('small', 'Состояние на момент миграции'))
      return row
    }))
  } catch (error) {
    list.replaceChildren(element('li', error.message))
  }
}

function render() {
  const filter = byId('filter').value
  const visible = deliveries.filter(delivery => {
    if (filter === 'active') return !finishedStatuses.has(delivery.status)
    return filter === 'all' || delivery.status === filter
  })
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
    if (delivery.responsibleId) {
      const role = delivery.responsibleRole === 'courier' ? 'Курьер' : 'Сборщик'
      const employee = couriers.find(item => item.id === delivery.responsibleId)
      card.append(element('small', 'Ответственный: ' + role + ' · ' + (employee?.label || delivery.responsibleId)))
    }
    const audit = element('details')
    const events = element('ol')
    audit.append(element('summary', 'История заказа'), events)
    audit.addEventListener('toggle', () => {
      if (audit.open) showHistory(delivery, events)
    })
    card.append(audit)
    const actions = element('div', null, 'actions')
    if (delivery.status === 'new') {
      actions.append(action('Взять в работу', () => transition(delivery, 'start')))
    }
    if (delivery.status === 'processing' && delivery.managerId === employeeId) {
      actions.append(action('Готов к доставке', () => transition(delivery, 'ready')))
    }
    if (delivery.status === 'ready') {
      const select = element('select')
      select.setAttribute('aria-label', 'Курьер')
      select.append(new Option('Выберите курьера', ''))
      for (const courier of couriers) select.append(new Option(courier.label, courier.id))
      const assign = action('Назначить', () => {
        if (select.value) return transition(delivery, 'courier', { courierId: select.value })
        notify('Выберите курьера.')
      })
      actions.append(select, assign)
    }
    if (delivery.status === 'assigned') actions.append(action('Курьер на карте', () =>
      openTracking(() => api(route + '/' + delivery.customerId + '/' + delivery.orderId + '/tracking'))))
    if (delivery.courierId) {
      const courier = couriers.find(item => item.id === delivery.courierId)
      actions.append(element('small', 'Курьер: ' + (courier?.label || delivery.courierId)))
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
  try {
    couriers = await api('/api/auth/logistics/couriers')
  } catch (error) {
    if (!token) throw error
    couriers = []
    notify('Список курьеров временно недоступен.')
  }
  render()
}

async function startSession() {
  const payload = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')
  employeeId = JSON.parse(atob(payload)).sub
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
      localStorage.setItem(session, token)
    } catch (error) {
      signOut()
      throw error
    } finally { form.elements.password.value = '' }
  })
})
byId('logout').addEventListener('click', () => { notify(''); signOut() })
byId('warehouse').addEventListener('click', () => run(async () => {
  const { warehouse } = await api(route + '/warehouse')
  choosePoint(warehouse?.point, {
    title: 'Склад и пункт выдачи',
    name: warehouse?.name ?? 'Склад',
    save: async (point, name) => {
      await api(route + '/warehouse', 'PUT', { name, point })
      notify('Точка склада сохранена.')
    },
  })
}))
byId('refresh').addEventListener('click', () => run(refresh))
byId('filter').addEventListener('change', render)
if (token) run(startSession)
