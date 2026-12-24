import { computed, createApp, onMounted, onUnmounted, ref, watch } from 'vue'
import template from './portal.html?raw'
import './style.css'

import { choosePoint } from './choosePoint.js'
import { openTracking } from './tracking.js'

const currency = new Intl.NumberFormat('ru-RU', {
  style: 'currency', currency: 'RUB', maximumFractionDigits: 0,
})

const sessionKey = 'begunok.orders.portal.session'

function restoreSession() {
  try {
    const saved = JSON.parse(localStorage.getItem(sessionKey))
    if (saved?.accessToken && Date.parse(saved.expiresAt) > Date.now()) return saved
    localStorage.removeItem(sessionKey)
  } catch {
    // The portal can still be used with an in-memory session.
  }
  return null
}

function storeSession(session) {
  try {
    if (session) localStorage.setItem(sessionKey, JSON.stringify(session))
    else localStorage.removeItem(sessionKey)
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
    const deliveryInfo = ref({})
    let polling = false
    let deliveryTimer

    async function refreshDeliveryInfo() {
      if (polling || page.value !== 'account' || session.value?.accountType !== 'customer') return
      polling = true
      const account = session.value
      try {
        const active = orders.value.filter(order =>
          !['delivered', 'cancelled'].includes(deliveryInfo.value[order.id]?.status ?? order.status))
        await Promise.all(active.map(async order => {
          try {
            const info = await api('logistic/customer/' + order.id + '/summary')
            if (session.value === account) deliveryInfo.value[order.id] = info
          } catch {
            if (session.value === account && deliveryInfo.value[order.id])
              deliveryInfo.value[order.id] = { status: deliveryInfo.value[order.id].status }
          }
        }))
      } finally { polling = false }
    }

    function deliveryEta(order) {
      const arrival = Date.parse(deliveryInfo.value[order.id]?.estimatedArrival)
      if (!Number.isFinite(arrival)) return ''
      const minutes = Math.ceil((arrival - Date.now()) / 60000)
      return minutes > 1 ? 'Курьер будет примерно через ' + minutes + ' мин.' : 'Курьер будет примерно через минуту.'
    }

    watch([page, orders], refreshDeliveryInfo)
    onMounted(() => { deliveryTimer = setInterval(refreshDeliveryInfo, 30000) })
    onUnmounted(() => clearInterval(deliveryTimer))
    const session = ref(restoreSession())
    const category = ref('Все')
    const query = ref('')
    const page = ref('catalog')
    const address = ref('')
    const deliveryPoint = ref(null)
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
      deliveryInfo.value = {}
      address.value = ''
      deliveryPoint.value = null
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
    }

    function selectDeliveryPoint() {
      choosePoint(deliveryPoint.value, {
        title: 'Точка доставки',
        loadSettings: () => api('logistic/customer/warehouse'),
        search: text => api('logistic/customer/addresses?' + new URLSearchParams({ q: text })),
        save: (point, label) => {
          deliveryPoint.value = point
          if (label) address.value = label
        },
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
      if (!deliveryPoint.value) {
        error.value = 'Отметьте точку доставки на карте.'
        return
      }
      return run(async () => {
        const payload = checkoutPayload()
        await api('logistic/customer/' + payload.requestId + '/destination', deliveryPoint.value, 'PUT')
        await submitOrder('orders/reserve', payload)
        paymentMethod.value = null
        page.value = 'payment'
      })
    }

    function checkoutPayload() {
      const payload = {
        address: address.value.trim(),
        items: lines.value.map(p => ({ productId: p.id, quantity: cart.value[p.id] })),
      }
      const fingerprint = JSON.stringify([payload, deliveryPoint.value])
      if (checkoutAttempt?.fingerprint !== fingerprint)
        checkoutAttempt = { fingerprint, requestId: crypto.randomUUID() }
      return { ...payload, requestId: checkoutAttempt.requestId }
    }

    function pay() {
      if (!paymentMethod.value || session.value?.accountType !== 'customer') return
      return run(async () => {
        const payload = checkoutPayload()
        await api('logistic/customer/' + payload.requestId + '/destination', deliveryPoint.value, 'PUT')
        const order = await submitOrder('orders', { ...payload, paymentMethod: paymentMethod.value })
        cart.value = {}
        checkoutAttempt = null
        completedOrder.value = order
        orders.value = [order, ...orders.value.filter(item => item.id !== order.id)]
        page.value = 'confirmation'
        try { await loadAvailability() }
        catch (failure) { catalogError.value = failure.message }
      })
    }

    function trackOrder(order) {
      openTracking(() => api('logistic/customer/' + order.id + '/tracking'))
    }

    const refreshCatalog = () => run(loadCatalog)

    onMounted(() => run(async () => {
      await loadCatalog()
    }))
    return {
      products, cart, orders, session, category, query, page, address, email, password,
      registering, busy, catalogError, error, paymentMethod, completedOrder, categories, filtered, lines, total,
      fullName, profileSaved, deliveryPoint, selectDeliveryPoint,
      trackOrder, deliveryInfo, deliveryEta, available, canAdd, isShort, change, refreshCatalog, signIn, signOut, showAccount, showProfile, saveProfile, checkout, pay,
      paymentLabel: method => ({ card: 'Тестовая карта', sbp: 'Тестовый СБП' })[method] ?? 'Тестовая оплата',
      money: value => currency.format(value),
      date: value => new Date(value).toLocaleString('ru-RU', { dateStyle: 'medium', timeStyle: 'short' }),
      orderStatus: value => ({
        accepted: 'Принят', assembling: 'Собирается', ready: 'Готов к доставке', courier_assigned: 'Курьер едет за заказом', out_for_delivery: 'Курьер в пути',
        delivered: 'Доставлен', cancelled: 'Отменён',
      })[value] ?? value,
    }
  },
}).mount('#app')
