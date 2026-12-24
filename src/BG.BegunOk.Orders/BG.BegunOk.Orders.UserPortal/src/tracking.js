import { loadLeaflet } from './mapLayers.js'

let opened
export function openTracking(load) {
  opened?.close()
  const dialog = document.createElement('dialog')
  opened = dialog
  dialog.style.width = 'min(94vw, 680px)'
  const status = document.createElement('p')
  status.setAttribute('role', 'status')
  const panel = document.createElement('div')
  panel.style.height = 'min(48vh, 360px)'
  panel.hidden = true
  const close = document.createElement('button')
  close.textContent = 'Закрыть карту'
  close.onclick = () => dialog.close()
  dialog.append(status, panel, close)
  document.body.append(dialog)
  dialog.showModal()
  let map, layer, loading = false
  async function refresh() {
    if (loading) return
    loading = true
    try {
      const result = await load()
      if (!dialog.open) return
      const summary = result.legs.map(leg => (leg.kind === 'pickup' ? 'До выдачи' : 'До клиента')
        + ': ' + (leg.meters / 1000).toFixed(2) + ' км, ~' + Math.ceil(leg.seconds / 60) + ' мин')
      if (result.estimatedArrival) summary.push('Прибытие ~' + new Date(result.estimatedArrival).toLocaleTimeString('ru-RU', { hour: '2-digit', minute: '2-digit' }))
      if (!result.courier) summary.push('Нет свежей геопозиции курьера')
      if (result.message) summary.push(result.message)
      status.textContent = summary.join(' · ')
      const markers = [['Пункт выдачи', result.pickup], ['Адрес доставки', result.destination], ['Курьер', result.courier]].filter(([, point]) => point)
      const leaflet = await loadLeaflet()
      if (!dialog.open) return
      if (!leaflet || !markers.length) return
      panel.hidden = false
      const newMap = !map
      if (newMap) {
        map = leaflet.map(panel)
        leaflet.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', { maxZoom: 19,
          attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors · <a href="https://openrouteservice.org/">openrouteservice</a>'
        }).addTo(map)
        layer = leaflet.layerGroup().addTo(map)
      }
      layer.clearLayers()
      const bounds = markers.map(([label, point]) => {
        const coordinate = [point.latitude, point.longitude]
        leaflet.circleMarker(coordinate, { radius: 7, fillOpacity: 0.9 }).bindTooltip(label, { permanent: true }).addTo(layer)
        return coordinate
      })
      const track = result.track.map(point => [point.latitude, point.longitude])
      if (track.length) leaflet.polyline(track).addTo(layer)
      if (newMap) map.fitBounds(bounds.concat(track), { maxZoom: 17, padding: [20, 20] })
    } catch (error) {
      status.textContent = error.status === 404 ? 'Курьер ещё не назначен или доставка завершена.' : error.message
      map?.remove()
      map = null
      panel.hidden = true
    } finally { loading = false }
  }
  status.textContent = 'Загружаем маршрут…'
  refresh()
  const timer = setInterval(refresh, 45000)
  dialog.addEventListener('close', () => {
    clearInterval(timer)
    map?.remove()
    map = null
    dialog.remove()
    if (opened === dialog) opened = null
  }, { once: true })
}
