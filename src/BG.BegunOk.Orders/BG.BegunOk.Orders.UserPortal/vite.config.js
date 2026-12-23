import { defineConfig } from 'vite'

const proxy = {
  '/api/customers': 'http://127.0.0.1:5105',
  '/api/auth': 'http://127.0.0.1:5101',
  '/api/logistic/customer': 'http://127.0.0.1:5104',
  '/api': 'http://127.0.0.1:5102',
}

export default defineConfig({
  resolve: { alias: { vue: 'vue/dist/vue.esm-bundler.js' } },
  server: { port: 5173, strictPort: true, proxy },
  preview: { port: 4173, strictPort: true, proxy },
})
