import { fileURLToPath } from 'node:url'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'
import { playwright } from '@vitest/browser-playwright'

export default defineConfig({
  root: fileURLToPath(new URL('.', import.meta.url)),
  plugins: [react()],
  cacheDir: fileURLToPath(
    new URL('./node_modules/.vite/application-users-browser', import.meta.url),
  ),
  resolve: {
    dedupe: [
      'react',
      'react-dom',
      'react-router',
      'react-router-dom',
      '@emotion/react',
      '@emotion/styled',
    ],
  },
  optimizeDeps: {
    entries: ['browser-tests/admin/ApplicationUsersDirectory.runtime.browser.tsx'],
    include: [
      'react',
      'react/jsx-runtime',
      'react/jsx-dev-runtime',
      'react-dom',
      'react-dom/client',
      'react-router',
      'react-router-dom',
      '@emotion/react',
      '@emotion/styled',
      '@mui/material',
      '@mui/material/styles',
      '@mui/icons-material/AddRounded',
      '@mui/icons-material/ArrowBackRounded',
      '@mui/icons-material/ArrowForwardRounded',
      '@mui/icons-material/CheckRounded',
      '@mui/icons-material/CloseRounded',
      '@mui/icons-material/DeleteOutlineRounded',
      '@mui/icons-material/EditRounded',
      '@mui/icons-material/ExpandMoreRounded',
      '@mui/icons-material/PeopleOutlineRounded',
      '@mui/icons-material/RefreshRounded',
      '@mui/icons-material/SaveRounded',
      '@mui/icons-material/SettingsRounded',
      '@mui/icons-material/SyncRounded',
      '@mui/icons-material/VisibilityOutlined',
      '@mui/icons-material/WarningAmberRounded',
    ],
  },
  test: {
    include: ['browser-tests/admin/ApplicationUsersDirectory.runtime.browser.tsx'],
    browser: {
      enabled: true,
      headless: true,
      provider: playwright(),
      instances: [{ browser: 'chromium' }],
      viewport: { width: 1366, height: 900 },
    },
  },
})
