import { computed, createApp, onMounted, ref } from 'vue'
import template from './portal.html?raw'
import './style.css'

const currency = new Intl.NumberFormat('ru-RU', {
  style: 'currency', currency: 'RUB', maximumFractionDigits: 0,
})

createApp({
  template,
  setup() {
    const products = ref([])
    const cart = ref({})
    const orders = ref([])
    const session = ref(null)
    const category = ref('Все')
    const query = ref('')
    const page = ref('catalog')
    const address = ref('')
    const email = ref('')
    const password = ref('')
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

    function change(id, delta) {
      cart.value[id] = Math.max(0, Math.min(20, (cart.value[id] || 0) + delta))
      if (cart.value[id] === 0) delete cart.value[id]
    }

    async function api(path, body) {
      const headers = {}
      if (session.value) headers.Authorization = 'Bearer ' + session.value.accessToken
      if (body) headers['Content-Type'] = 'application/json'
      const response = await fetch('/api/' + path, {
        method: body ? 'POST' : 'GET', headers, body: body && JSON.stringify(body),
        cache: 'no-store',
      })
      const data = await response.json().catch(() => null)
      if (!response.ok) {
        if (response.status === 401 && !path.startsWith('auth/')) {
          signOut()
          page.value = 'account'
          throw new Error('Войдите снова, чтобы продолжить.')
        }
        throw new Error(data?.message || (response.status === 429
          ? 'Слишком много попыток. Попробуйте через минуту.'
          : 'Сервис временно недоступен. Попробуйте ещё раз.'))
      }
      return data
    }

    async function loadCatalog() {
      catalogError.value = ''
      try { products.value = await api('catalog') }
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
        password.value = ''
        page.value = 'catalog'
      })
    }

    function signOut() {
      session.value = null
      orders.value = []
      address.value = ''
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

    function checkout() {
      if (!session.value) return showAccount()
      if (session.value.accountType !== 'customer' || busy.value || !lines.value.length) return
      if (address.value.trim().length < 5) {
        error.value = 'Укажите адрес доставки.'
        return
      }
      return run(async () => {
        await api('orders/reserve', checkoutPayload())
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
        const order = await api('orders', { ...checkoutPayload(), paymentMethod: paymentMethod.value })
        cart.value = {}
        checkoutAttempt = null
        completedOrder.value = order
        orders.value = [order, ...orders.value.filter(item => item.id !== order.id)]
        page.value = 'confirmation'
      })
    }

    onMounted(loadCatalog)
    return {
      products, cart, orders, session, category, query, page, address, email, password,
      registering, busy, catalogError, error, paymentMethod, completedOrder, categories, filtered, lines, total,
      change, loadCatalog, signIn, signOut, showAccount, checkout, pay,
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
