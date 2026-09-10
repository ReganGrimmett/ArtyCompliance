import react
  from '@vitejs/plugin-react'

import {
  defineConfig,
} from 'vitest/config'

import {
  playwright,
} from '@vitest/browser-playwright'

export default defineConfig({
  plugins: [
    react(),
  ],

  test: {
    include: [
      'browser-tests/**/*.runtime.browser.tsx',
    ],

    browser: {
      enabled:
        true,

      provider:
        playwright(),

      headless:
        true,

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
