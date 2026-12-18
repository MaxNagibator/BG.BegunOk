window.ordersArm = {
  restore() { return sessionStorage.getItem('begunok.orders.arm.token') },
  save(token) {
    if (token) sessionStorage.setItem('begunok.orders.arm.token', token)
    else sessionStorage.removeItem('begunok.orders.arm.token')
  },
  open(dialog) { if (!dialog.open) dialog.showModal() },
  close(dialog) { if (dialog.open) dialog.close() },
}
