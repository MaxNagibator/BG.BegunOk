const scripts = new Map()
const tomsk = { latitude: 56.4846, longitude: 84.9491 }

function load(url, integrity) {
  if (scripts.has(url)) return scripts.get(url)
  const promise = new Promise((resolve, reject) => {
    const script = document.createElement('script')
    script.async = true
    script.src = url
    if (integrity) { script.integrity = integrity; script.crossOrigin = 'anonymous' }
    const timeout = setTimeout(fail, 7000)
    function fail() {
      clearTimeout(timeout)
      script.remove()
      reject(new Error('Подложка не загрузилась.'))
    }
    script.onload = () => { clearTimeout(timeout); resolve() }
    script.onerror = fail
    document.head.append(script)
  })
  scripts.set(url, promise)
  promise.catch(() => scripts.delete(url))
  return promise
}

let leafletStyles

export async function loadLeaflet() {
  if (!leafletStyles) {
    leafletStyles = new Promise((resolve, reject) => {
      const css = document.createElement('link')
      css.rel = 'stylesheet'
      css.href = 'https://unpkg.com/leaflet@1.9.4/dist/leaflet.css'
      css.integrity = 'sha256-p4NxAoJBhIIN+hmNHrzRCf9tD/miZyoHS5obTRR9BMY='
      css.crossOrigin = 'anonymous'
      const timeout = setTimeout(fail, 7000)
      function fail() {
        clearTimeout(timeout)
        css.remove()
        reject(new Error('Стили карты не загрузились.'))
      }
      css.onload = () => { clearTimeout(timeout); resolve() }
      css.onerror = fail
      document.head.append(css)
    })
    leafletStyles.catch(() => { leafletStyles = null })
  }
  await Promise.all([
    leafletStyles,
    load('https://unpkg.com/leaflet@1.9.4/dist/leaflet.js', 'sha256-20nQCchB9co0qIjJZRGuk2/Z9VM+kNiyxNV1lvTlZBo='),
  ])
  return window.L
}

export async function makeLayer(provider, host, initial, key, pick) {
  const center = initial ?? tomsk
  const latLng = value => [value.latitude, value.longitude]
  const lngLat = value => [value.longitude, value.latitude]
  let marker
  if (provider === 'yandex') {
    await load('https://api-maps.yandex.ru/2.1/?lang=ru_RU&apikey=' + encodeURIComponent(key))
    const yandex = window.ymaps
    await new Promise((resolve, reject) => {
      const timeout = setTimeout(() => reject(new Error('Яндекс Карты не загрузились.')), 5000)
      yandex.ready(() => { clearTimeout(timeout); resolve() })
    })
    if (!host.isConnected) return null
    const map = new yandex.Map(host, { center: latLng(center), zoom: 15, controls: ['zoomControl'] })
    map.events.add('click', event => pick(...event.get('coords')))
    return {
      mark(point) {
        if (marker) marker.geometry.setCoordinates(latLng(point))
        else { marker = new yandex.Placemark(latLng(point)); map.geoObjects.add(marker) }
      },
      pan(point) { map.setCenter(latLng(point), 17) },
      destroy() { map.destroy() },
    }
  }
  if (provider === 'twoGis') {
    await load('https://mapgl.2gis.com/api/js/v1')
    if (!host.isConnected) return null
    const api = window.mapgl
    const map = new api.Map(host, { center: lngLat(center), zoom: 15, key })
    map.on('click', ({ lngLat: [longitude, latitude] }) => pick(latitude, longitude))
    return {
      mark(point) {
        marker?.destroy()
        marker = new api.Marker(map, { coordinates: lngLat(point) })
      },
      pan(point) { map.setCenter(lngLat(point)); map.setZoom(17) },
      destroy() { map.destroy() },
    }
  }
  const leaflet = await loadLeaflet()
  if (!host.isConnected) return null
  const map = leaflet.map(host).setView(latLng(center), 15)
  map.attributionControl.setPrefix(false)
  leaflet.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
    maxZoom: 19, attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
  }).addTo(map)
  map.on('click', event => pick(event.latlng.lat, event.latlng.lng))
  return {
    mark(point) {
      if (marker) marker.setLatLng(latLng(point))
      else marker = leaflet.circleMarker(latLng(point), { radius: 8, fillOpacity: 0.9, interactive: false }).addTo(map)
    },
    pan(point) { map.setView(latLng(point), 17) },
    destroy() { map.remove() },
  }
}
