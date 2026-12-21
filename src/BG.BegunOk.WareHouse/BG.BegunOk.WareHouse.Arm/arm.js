const byId = id => document.getElementById(id)
const login = byId('login-form')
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
  showIdentity(null)
  document.querySelector('dialog[open]')?.close()
  byId('workspace').hidden = true
  byId('login').hidden = false
}

function showIdentity(account) {
  const identity = byId('signed-in')
  identity.hidden = !account
  identity.textContent = account?.login || account?.email || ''
}

async function restoreIdentity() {
  const savedToken = token
  try {
    const account = await api('auth/me')
    if (token === savedToken) showIdentity(account)
  } catch (error) {
    if (token === savedToken || !token) notify(error.message, true)
  }
}

function showWorkspace() {
  byId('login').hidden = true
  byId('workspace').hidden = false
}

async function api(path, body, method = body ? 'POST' : 'GET') {
  const requestToken = token
  const headers = {}
  if (requestToken) headers.Authorization = 'Bearer ' + requestToken
  if (body) headers['Content-Type'] = 'application/json'
  const response = await fetch('/api/' + path, {
    method, headers, body: body && JSON.stringify(body), cache: 'no-store',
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

function editableRow(values, action) {
  const tr = row(values)
  const button = document.createElement('button')
  button.type = 'button'
  button.className = 'secondary'
  button.textContent = 'Редактировать'
  button.addEventListener('click', action)
  tr.insertCell().append(button)
  return tr
}

function openEditor(kind, values = {}, title) {
  const dialog = byId(kind + '-dialog')
  const form = byId(kind + '-form')
  form.reset()
  form.dataset.recordId = values.id || ''
  const error = form.querySelector('.form-error')
  error.hidden = true
  for (const [field, value] of Object.entries(values)) {
    const input = form.elements.namedItem(field)
    if (input) input.value = value || ''
  }
  if (kind === 'product') form.elements.article.readOnly = Boolean(values.id)
  if (title) byId(kind + '-title').textContent = title
  dialog.showModal()
}

function setOptions(id, options) {
  const select = byId(id)
  const selected = select.value
  select.replaceChildren(...options.map(([value, label]) => new Option(label, value)))
  if (options.some(([value]) => value === selected)) select.value = selected
}

function productRow({ id, article, name }) {
  const tr = editableRow([article, name || '—'], () => openEditor('product', { id, article, name }, 'Редактировать товар'))
  return appendDeleteButton(tr, 'products/' + id, 'Удалить товар «' + (name || article) + '»?', 'Товар удалён.')
}

function supplierRow(supplier) {
  const tr = editableRow([supplier.name, supplier.contact || '—'],
    () => openEditor('supplier', supplier, 'Редактировать поставщика'))
  return appendDeleteButton(tr, 'suppliers/' + supplier.id, 'Удалить поставщика «' + supplier.name + '»?', 'Поставщик удалён.')
}

function appendDeleteButton(tr, path, confirmation, success) {
  const button = document.createElement('button')
  button.type = 'button'
  button.className = 'secondary'
  button.textContent = 'Удалить'
  button.addEventListener('click', () => {
    if (!window.confirm(confirmation)) return
    run(button, async () => {
      await api('warehouse/' + path, undefined, 'DELETE')
      await refresh()
      notify(success)
    })
  })
  tr.lastElementChild.append(' ', button)
  return tr
}

async function refresh() {
  const [balances, productCards, suppliers, supplierMovements, movements] = await Promise.all([
    api('warehouse/stock'),
    api('warehouse/products'),
    api('warehouse/suppliers'),
    api('warehouse/supplier-movements'),
    api('warehouse/allocations'),
  ])
  const productNames = new Map(productCards.map(({ article, name }) => [article, name]))
  const productLabel = article => {
    const name = productNames.get(article)
    return name ? name + ' (' + article + ')' : article
  }
  byId('balances').replaceChildren(...balances.map(item =>
    row([productLabel(item.productId), item.available, item.reserved, item.writtenOff])))
  const productOptions = productCards.map(({ article }) => [article, productLabel(article)])
  setOptions('movement-products', productOptions)
  setOptions('suppliers', suppliers.map(supplier => [supplier.id, supplier.name]))
  byId('product-list').replaceChildren(...productCards.map(productRow))
  byId('supplier-list').replaceChildren(...suppliers.map(supplierRow))
  const supplierNames = new Map(suppliers.map(supplier => [supplier.id, supplier.name]))
  byId('supplier-movements').replaceChildren(...supplierMovements.map(item => row([
    new Date(item.at).toLocaleString('ru-RU'),
    item.inbound ? 'Разгрузка' : 'Погрузка',
    supplierNames.get(item.supplierId),
    productLabel(item.productId),
    item.quantity,
  ])))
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
      showIdentity(session)
      showWorkspace()
    } catch (error) {
      showLogin()
      throw error
    } finally {
      login.elements.password.value = ''
    }
  })
})

const menu = document.querySelectorAll('[data-panel]')
for (const tab of menu) {
  tab.addEventListener('click', () => {
    for (const item of menu) {
      const active = item === tab
      if (active) item.setAttribute('aria-current', 'true')
      else item.removeAttribute('aria-current')
      byId(item.dataset.panel).hidden = !active
    }
  })
}

const newTitles = { product: 'Новый товар', supplier: 'Новый поставщик' }
for (const button of document.querySelectorAll('[data-open]')) {
  const kind = button.dataset.open
  button.addEventListener('click', () => openEditor(kind, {}, newTitles[kind]))
}

for (const [kind, path, success] of [
  ['product', 'products', 'Карточка товара сохранена.'],
  ['supplier', 'suppliers', 'Карточка поставщика сохранена.'],
  ['supplier-movement', 'supplier-movements', 'Операция проведена.'],
]) {
  const form = byId(kind + '-form')
  const dialog = byId(kind + '-dialog')
  const submit = form.querySelector('[type=submit]')
  const cancel = form.querySelector('[data-close]')
  const errorMessage = form.querySelector('.form-error')
  cancel.addEventListener('click', () => dialog.close())
  dialog.addEventListener('cancel', event => {
    if (submit.disabled) event.preventDefault()
  })
  form.addEventListener('submit', async event => {
    event.preventDefault()
    if (submit.disabled) return

    const fields = Object.fromEntries(new FormData(form))
    if (form.elements.quantity) fields.quantity = Number(fields.quantity)
    const method = form.dataset.recordId ? 'PUT' : 'POST'
    if (kind === 'product' && method === 'PUT') {
      fields.id = form.dataset.recordId
      delete fields.article
    }
    const url = kind === 'supplier' && method === 'PUT' ? path + '/' + form.dataset.recordId : path

    submit.disabled = true
    cancel.disabled = true
    errorMessage.hidden = true
    notify('')
    try {
      await api('warehouse/' + url, fields, method)
      dialog.close()
      await refresh()
      notify(success)
    } catch (error) {
      if (dialog.open) {
        errorMessage.textContent = error.message
        errorMessage.hidden = false
      } else {
        notify(error.message, true)
      }
    } finally {
      submit.disabled = false
      cancel.disabled = false
    }
  })
}

const profileDialog = byId('profile-dialog')
byId('profile-close').addEventListener('click', () => profileDialog.close())

byId('signed-in').addEventListener('click', event => {
  const savedToken = token
  run(event.currentTarget, async () => {
    const profile = await api('auth/me')
    if (token !== savedToken) return
    byId('profile-email').textContent = profile.email
    for (const name of ['lastName', 'firstName', 'middleName']) {
      byId('profile-' + name).textContent = profile[name] || '—'
    }
    profileDialog.showModal()
  })
})

byId('refresh').addEventListener('click', event => run(event.currentTarget, refresh))
byId('logout').addEventListener('click', () => { showLogin(); notify('') })

if (token) {
  showWorkspace()
  run(byId('refresh'), refresh)
  restoreIdentity()
}
