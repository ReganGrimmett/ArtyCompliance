import {
  fileURLToPath,
} from 'node:url'

import react
  from '@vitejs/plugin-react'

import {
  defineConfig,
} from 'vitest/config'

import {
  playwright,
} from '@vitest/browser-playwright'

export default defineConfig({
  root:
    fileURLToPath(
      new URL(
        '.',
        import.meta.url,
      ),
    ),

  plugins: [
    react(),
  ],

  cacheDir:
    fileURLToPath(
      new URL(
        './node_modules/.vite/tasks-browser',
        import.meta.url,
      ),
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
    entries: [
      'browser-tests/compliance/ComplianceOperationsTasks.runtime.browser.tsx',
    ],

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
    ],
  },

  test: {
    include: [
      'browser-tests/compliance/ComplianceOperationsTasks.runtime.browser.tsx',
    ],

    browser: {
      enabled:
        true,

      headless:
        true,

      provider:
        playwright(),

      instances: [
        {
          browser:
            'chromium',
        },
      ],

      viewport: {
        width:
          1440,

        height:
          900,
      },
    },
  },
})