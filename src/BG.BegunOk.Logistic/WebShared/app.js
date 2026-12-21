const mode = document.body.dataset.mode
const manager = mode === 'dispatch'
const route = '/api/logistic/' + mode
const session = 'begunok.logistics.' + mode
const byId = id => document.getElementById(id)
const labels = { new: 'Новый', processing: 'В работе', ready: 'Готов к доставке', assigned: 'У курьера', delivered: 'Доставлен' }
let token = sessionStorage.getItem(session)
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
    throw new Error(manager ? 'Нужно право «Диспетчеризация доставок».' : 'Нужно право «Работа курьером».')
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
    card.append(element('h2', delivery.order.address))
    card.append(element('small', 'Заказ ' + delivery.orderId.slice(0, 8).toUpperCase()))
    const packageDetails = element('details')
    const list = element('ul')
    for (const item of delivery.order.items) list.append(element('li', item.name + ' × ' + item.quantity))
    packageDetails.append(element('summary', 'Состав заказа'), list)
    card.append(packageDetails)
    const actions = element('div', null, 'actions')
    if (manager && delivery.status === 'new') {
      actions.append(action('Взять в работу', () => transition(delivery, 'start')))
    }
    if (manager && delivery.status === 'processing' && delivery.managerId === employeeId) {
      actions.append(action('Готов к доставке', () => transition(delivery, 'ready')))
    }
    if (manager && delivery.status === 'ready') {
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
    if (manager && delivery.courierId) {
      const courier = couriers.find(item => item.id === delivery.courierId)
      actions.append(element('small', 'Курьер: ' + (courier?.label || delivery.courierId)))
    }
    if (!manager && delivery.status === 'ready') {
      actions.append(action('Взять доставку', () => transition(delivery, 'claim')))
    }
    if (!manager && delivery.status === 'assigned') {
      actions.append(action('Доставил', () => transition(delivery, 'complete')))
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
  if (manager) {
    try {
      couriers = await api('/api/auth/logistics/couriers')
    } catch (error) {
      if (!token) throw error
      couriers = []
      notify('Список курьеров временно недоступен.')
    }
  }
  render()
}

async function startSession() {
  if (manager) {
    const payload = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')
    employeeId = JSON.parse(atob(payload)).sub
  }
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
byId('refresh').addEventListener('click', () => run(refresh))
byId('filter').addEventListener('change', render)
if (token) run(startSession)
if (!manager && 'serviceWorker' in navigator) {
  navigator.serviceWorker.register('/sw.js').catch(() => {})
}
