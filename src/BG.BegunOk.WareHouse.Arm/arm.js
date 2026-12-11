const byId = id => document.getElementById(id)
const login = byId('login-form')
const receipt = byId('receipt-form')
const message = byId('message')
const sessionKey = 'begunok.warehouse.accessToken'
let token = sessionStorage.getItem(sessionKey)

function notify(text, error = false) {
  message.textContent = text
  message.hidden = !text
  message.classList.toggle('error', error)
}

function showLogin() {
  token = null
  sessionStorage.removeItem(sessionKey)
  byId('workspace').hidden = true
  byId('login').hidden = false
}

function showWorkspace() {
  byId('login').hidden = true
  byId('workspace').hidden = false
}

async function api(path, body) {
  const requestToken = token
  const headers = {}
  if (requestToken) headers.Authorization = 'Bearer ' + requestToken
  if (body) headers['Content-Type'] = 'application/json'
  const response = await fetch('/api/' + path, {
    method: body ? 'POST' : 'GET', headers, body: body && JSON.stringify(body), cache: 'no-store',
  })
  if (response.status === 401 && requestToken && requestToken === token) {
    showLogin()
    throw new Error('Войдите снова.')
  }
  if (response.status === 403) {
    if (path === 'warehouse/stock' && requestToken && requestToken === token) showLogin()
    throw new Error('Для входа нужно право warehouse.manage.')
  }
  const data = await response.json().catch(() => null)
  if (!response.ok) throw new Error(data?.message || 'Склад временно недоступен.')
  return data
}

function row(values) {
  const tr = document.createElement('tr')
  for (const value of values) {
    const td = tr.insertCell()
    td.textContent = value
  }
  return tr
}

async function refresh() {
  const { balances, movements } = await api('warehouse/stock')
  byId('balances').replaceChildren(...balances.map(item =>
    row([item.productId, item.available, item.reserved, item.writtenOff])))
  const products = byId('products')
  const selected = products.value
  products.replaceChildren(...balances.map(item => new Option(item.productId, item.productId)))
  if (balances.some(item => item.productId === selected)) products.value = selected
  byId('movements').replaceChildren(...movements.map(item => row([
    item.requestId,
    Object.entries(item.items).map(([id, quantity]) => id + ' × ' + quantity).join(', '),
    item.status === 'reserved' ? 'Зарезервировано' : 'Списано',
    item.expiresAt ? new Date(item.expiresAt).toLocaleString('ru-RU') : '—',
  ])))
  byId('empty').hidden = Boolean(movements.length)
  byId('movements-table').hidden = !movements.length
}

async function run(button, action) {
  button.disabled = true
  notify('')
  try { await action() }
  catch (error) { notify(error.message, true) }
  finally { button.disabled = false }
}

login.addEventListener('submit', event => {
  event.preventDefault()
  run(login.querySelector('button'), async () => {
    const credentials = Object.fromEntries(new FormData(login))
    try {
      const session = await api('auth/login', credentials)
      token = session.accessToken
      await refresh()
      sessionStorage.setItem(sessionKey, token)
      showWorkspace()
    } catch (error) {
      showLogin()
      throw error
    } finally {
      login.elements.password.value = ''
    }
  })
})

receipt.addEventListener('submit', event => {
  event.preventDefault()
  run(receipt.querySelector('button'), async () => {
    const form = new FormData(receipt)
    await api('warehouse/receipts', {
      productId: form.get('productId'), quantity: Number(form.get('quantity')),
    })
    receipt.elements.quantity.value = ''
    await refresh()
    notify('Товар оприходован.')
  })
})

byId('refresh').addEventListener('click', event => run(event.currentTarget, refresh))
byId('logout').addEventListener('click', () => { showLogin(); notify('') })

if (token) {
  showWorkspace()
  run(byId('refresh'), refresh)
}
