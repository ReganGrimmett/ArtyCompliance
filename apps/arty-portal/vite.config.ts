import { fileURLToPath, URL } from 'node:url'
import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      '/api': {
        target: 'http://localhost:5128',
        changeOrigin: true,
      },
    },
  },
  build: {
    rollupOptions: {
      input: {
        main: fileURLToPath(
          new URL('./index.html', import.meta.url),
        ),
        redirect: fileURLToPath(
          new URL('./redirect.html', import.meta.url),
        ),
      },
    },
  },
})
