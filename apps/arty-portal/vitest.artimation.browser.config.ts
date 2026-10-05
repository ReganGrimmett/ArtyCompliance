import { fileURLToPath } from 'node:url'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'
import { playwright } from '@vitest/browser-playwright'
export default defineConfig({ root: fileURLToPath(new URL('.', import.meta.url)), plugins: [react()],
  optimizeDeps: { include: ['@mui/icons-material/EditOutlined', '@mui/icons-material/ScheduleRounded', '@mui/icons-material/StorageRounded'] },
  test: { include: ['browser-tests/artimation/**/*.runtime.browser.tsx'], maxWorkers: 1,
    browser: { enabled: true, headless: true, provider: playwright(), instances: [{ browser: 'chromium' }],
      viewport: { width: 1366, height: 900 } } } })