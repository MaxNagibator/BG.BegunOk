import { computed, createApp, onMounted, ref } from 'vue'
import template from './portal.html?raw'
import './style.css'

const currency = new Intl.NumberFormat('ru-RU', {
  style: 'currency', currency: 'RUB', maximumFractionDigits: 0,
})

const sessionKey = 'begunok.orders.portal.session'

function restoreSession() {
  try {
    const saved = JSON.parse(sessionStorage.getItem(sessionKey))
    if (saved?.accessToken && Date.parse(saved.expiresAt) > Date.now()) return saved
    sessionStorage.removeItem(sessionKey)
  } catch {
    // The portal can still be used with an in-memory session.
  }
  return null
}

function storeSession(session) {
  try {
    if (session) sessionStorage.setItem(sessionKey, JSON.stringify(session))
    else sessionStorage.removeItem(sessionKey)
  } catch {
    // Storage may be disabled in the browser.
  }
}

createApp({
  template,
  setup() {
    const products = ref([])
    const cart = ref({})
    const stock = ref(null)
    const orders = ref([])
    const session = ref(restoreSession())
    const category = ref('Все')
    const query = ref('')
    const page = ref('catalog')
    const address = ref('')
    const savedAddresses = ref([])
    const newAddress = ref('')
    const email = ref('')
    const password = ref('')
    const fullName = ref('')
    const profileSaved = ref(false)
    const registering = ref(false)
    const busy = ref(false)
    const catalogError = ref('')
    const error = ref('')
    const paymentMethod = ref(null)
    const completedOrder = ref(null)
    let checkoutAttempt = null

    const categories = computed(() => ['Все', ...new Set(products.value.map(p => p.category))])
    const filtered = computed(() => products.value.filter(p =>
      (category.value === 'Все' || p.category === category.value) &&
      p.name.toLocaleLowerCase('ru').includes(query.value.trim().toLocaleLowerCase('ru'))))
    const lines = computed(() => products.value.filter(p => cart.value[p.id] > 0))
    const total = computed(() => lines.value.reduce((sum, p) => sum + p.price * cart.value[p.id], 0))

    const available = id => stock.value === null ? null : stock.value[id] ?? 0
    const canAdd = id => available(id) !== null && (cart.value[id] || 0) < Math.min(20, available(id))
    const isShort = id => available(id) !== null && cart.value[id] > available(id)

    function change(id, delta) {
      if (busy.value) return
      if (delta < 0) {
        if (cart.value[id] > 1) cart.value[id]--
        else delete cart.value[id]
        return
      }
      if (!canAdd(id)) return
      return run(async () => {
        await loadAvailability()
        if (canAdd(id)) cart.value[id] = (cart.value[id] || 0) + 1
      })
    }

    async function loadAvailability() {
      try { stock.value = await api('catalog/availability') }
      catch (failure) {
        stock.value = null
        throw failure
      }
    }

    async function submitOrder(path, payload) {
      try { return await api(path, payload) }
      catch (failure) {
        if (failure.status === 409) {
          page.value = 'catalog'
          try { await loadAvailability() }
          catch (stockFailure) { catalogError.value = stockFailure.message }
        }
        throw failure
      }
    }

    async function api(path, body, method = body ? 'POST' : 'GET') {
      const headers = {}
      const authenticated = session.value && ![
        'catalog', 'catalog/availability', 'auth/login', 'auth/register',
      ].includes(path)
      if (authenticated) headers.Authorization = 'Bearer ' + session.value.accessToken
      if (body) headers['Content-Type'] = 'application/json'
      const response = await fetch('/api/' + path, {
        method, headers, body: body && JSON.stringify(body),
        cache: 'no-store',
      })
      const data = await response.json().catch(() => null)
      if (!response.ok) {
        if (response.status === 401 && authenticated) {
          signOut()
          page.value = 'account'
          throw new Error('Войдите снова, чтобы продолжить.')
        }
        const failure = new Error(data?.message || (response.status === 429
          ? 'Слишком много попыток. Попробуйте через минуту.'
          : 'Сервис временно недоступен. Попробуйте ещё раз.'))
        failure.status = response.status
        throw failure
      }
      return data
    }

    async function loadCatalog() {
      catalogError.value = ''
      try {
        products.value = await api('catalog')
        await loadAvailability()
      }
      catch (failure) { catalogError.value = failure.message }
    }

    async function run(action) {
      if (busy.value) return
      busy.value = true
      error.value = ''
      try { await action() }
      catch (failure) { error.value = failure.message }
      finally { busy.value = false }
    }

    function signIn() {
      return run(async () => {
        session.value = await api(registering.value ? 'auth/register' : 'auth/login', {
          email: email.value, password: password.value,
        })
        storeSession(session.value)
        password.value = ''
        page.value = 'catalog'
        if (session.value.accountType === 'customer')
          savedAddresses.value = await api('customers/addresses')
      })
    }

    function signOut() {
      session.value = null
      storeSession(null)
      fullName.value = ''
      profileSaved.value = false
      password.value = ''
      page.value = 'catalog'
      orders.value = []
      address.value = ''
      savedAddresses.value = []
      newAddress.value = ''
      checkoutAttempt = null
      paymentMethod.value = null
      completedOrder.value = null
      error.value = ''
    }

    function showAccount() {
      page.value = 'account'
      error.value = ''
      if (session.value?.accountType === 'customer')
        return run(async () => { orders.value = await api('orders') })
    }

    function showProfile() {
      fullName.value = session.value.fullName ?? ''
      profileSaved.value = false
      error.value = ''
      page.value = 'profile'
      return run(async () => { savedAddresses.value = await api('customers/addresses') })
    }

    function addAddress() {
      return run(async () => {
        const { address: saved } = await api('customers/addresses', { address: newAddress.value })
        if (!savedAddresses.value.includes(saved)) savedAddresses.value.push(saved)
        newAddress.value = ''
      })
    }

    function removeAddress(saved) {
      return run(async () => {
        await api('customers/addresses?' + new URLSearchParams({ address: saved }), undefined, 'DELETE')
        savedAddresses.value = savedAddresses.value.filter(item => item !== saved)
      })
    }

    function saveProfile() {
      profileSaved.value = false
      return run(async () => {
        const profile = await api('auth/profile', { fullName: fullName.value }, 'PUT')
        session.value.fullName = profile.fullName
        storeSession(session.value)
        fullName.value = profile.fullName
        profileSaved.value = true
      })
    }

    function checkout() {
      if (!session.value) return showAccount()
      if (session.value.accountType !== 'customer' || busy.value || !lines.value.length) return
      if (address.value.trim().length < 5) {
        error.value = 'Укажите адрес доставки.'
        return
      }
      return run(async () => {
        await submitOrder('orders/reserve', checkoutPayload())
        paymentMethod.value = null
        page.value = 'payment'
      })
    }

    function checkoutPayload() {
      const payload = {
        address: address.value.trim(),
        items: lines.value.map(p => ({ productId: p.id, quantity: cart.value[p.id] })),
      }
      const fingerprint = JSON.stringify(payload)
      if (checkoutAttempt?.fingerprint !== fingerprint)
        checkoutAttempt = { fingerprint, requestId: crypto.randomUUID() }
      return { ...payload, requestId: checkoutAttempt.requestId }
    }

    function pay() {
      if (!paymentMethod.value || session.value?.accountType !== 'customer') return
      return run(async () => {
        const order = await submitOrder('orders', { ...checkoutPayload(), paymentMethod: paymentMethod.value })
        cart.value = {}
        checkoutAttempt = null
        completedOrder.value = order
        orders.value = [order, ...orders.value.filter(item => item.id !== order.id)]
        page.value = 'confirmation'
        try { await loadAvailability() }
        catch (failure) { catalogError.value = failure.message }
      })
    }

    const refreshCatalog = () => run(loadCatalog)

    onMounted(() => run(async () => {
      await loadCatalog()
      if (session.value?.accountType === 'customer')
        savedAddresses.value = await api('customers/addresses')
    }))
    return {
      products, cart, orders, session, category, query, page, address, email, password,
      registering, busy, catalogError, error, paymentMethod, completedOrder, categories, filtered, lines, total,
      fullName, profileSaved, savedAddresses, newAddress, addAddress, removeAddress,
      available, canAdd, isShort, change, refreshCatalog, signIn, signOut, showAccount, showProfile, saveProfile, checkout, pay,
      paymentLabel: method => ({ card: 'Тестовая карта', sbp: 'Тестовый СБП' })[method] ?? 'Тестовая оплата',
      money: value => currency.format(value),
      date: value => new Date(value).toLocaleString('ru-RU', { dateStyle: 'medium', timeStyle: 'short' }),
      orderStatus: value => ({
        accepted: 'Принят', assembling: 'Собирается', out_for_delivery: 'В пути',
        delivered: 'Доставлен', cancelled: 'Отменён',
      })[value] ?? value,
    }
  },
}).mount('#app')
