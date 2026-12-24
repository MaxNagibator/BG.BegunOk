export function choosePoint(initial, { title, name = null, save }) {
  const leaflet = window.L
  if (!leaflet) throw new Error('Карта не загрузилась.')
  const dialog = document.createElement('dialog')
  dialog.style.width = 'min(94vw, 680px)'
  const heading = document.createElement('h2')
  heading.textContent = title
  dialog.append(heading)
  const nameInput = document.createElement('input')
  if (name !== null) {
    const label = document.createElement('label')
    label.textContent = 'Название склада'
    nameInput.value = name
    nameInput.maxLength = 120
    label.append(nameInput)
    dialog.append(label)
  }
  const help = document.createElement('p')
  help.textContent = 'Нажмите на карту, чтобы поставить точку.'
  help.setAttribute('role', 'status')
  const panel = document.createElement('div')
  panel.style.height = 'min(48vh, 360px)'
  const actions = document.createElement('div')
  for (const [label, action] of [
    ['Моя геопозиция', () => {
      if (!navigator.geolocation) { help.textContent = 'Геопозиция доступна по HTTPS или на localhost.'; return }
      navigator.geolocation.getCurrentPosition(({ coords }) => {
        if (!dialog.open) return
        setPoint(coords.latitude, coords.longitude)
        map.setView([coords.latitude, coords.longitude], 17)
      }, () => { if (dialog.open) help.textContent = 'Не удалось определить геопозицию. Отметьте точку вручную.' })
    }],
    ['Сохранить точку', async () => {
      if (!point) { help.textContent = 'Сначала отметьте точку на карте.'; return }
      const warehouseName = nameInput.value.trim()
      if (name !== null && !warehouseName) { help.textContent = 'Укажите название склада.'; return }
      for (const button of actions.children) button.disabled = true
      try {
        await save(point, warehouseName)
        if (dialog.open) dialog.close()
      } catch (error) {
        help.textContent = error.message
      } finally {
        for (const button of actions.children) button.disabled = false
      }
    }],
    ['Отмена', () => dialog.close()],
  ]) {
    const button = document.createElement('button')
    button.type = 'button'
    button.textContent = label
    button.onclick = action
    actions.append(button)
  }
  dialog.append(help, panel, actions)
  document.body.append(dialog)
  dialog.showModal()

  let point
  let marker
  const map = leaflet.map(panel).setView(initial ? [initial.latitude, initial.longitude] : [55, 60], initial ? 15 : 3)
  map.attributionControl.setPrefix(false)
  leaflet.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
    maxZoom: 19, attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors',
  }).addTo(map)
  function setPoint(latitude, longitude) {
    point = { latitude: Number(latitude.toFixed(6)), longitude: Number(longitude.toFixed(6)) }
    if (marker) marker.setLatLng([latitude, longitude])
    else marker = leaflet.circleMarker([latitude, longitude], { radius: 8, fillOpacity: 0.9 }).addTo(map)
    help.textContent = 'Точка: ' + point.latitude.toFixed(6) + ', ' + point.longitude.toFixed(6)
  }
  if (name !== null && initial) setPoint(initial.latitude, initial.longitude)
  map.on('click', event => setPoint(event.latlng.lat, event.latlng.lng))
  dialog.addEventListener('close', () => { map.remove(); dialog.remove() }, { once: true })
}
