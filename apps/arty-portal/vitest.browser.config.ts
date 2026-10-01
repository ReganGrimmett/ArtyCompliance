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

  optimizeDeps: {
    include: [
      '@emotion/react',
      '@emotion/styled',
      '@mui/icons-material/AccountTreeRounded',
      '@mui/icons-material/AddRounded',
      '@mui/icons-material/AdminPanelSettingsRounded',
      '@mui/icons-material/ApartmentRounded',
      '@mui/icons-material/AppsRounded',
      '@mui/icons-material/BlockRounded',
      '@mui/icons-material/BusinessRounded',
      '@mui/icons-material/CheckCircleRounded',
      '@mui/icons-material/DashboardRounded',
      '@mui/icons-material/DevicesOtherRounded',
      '@mui/icons-material/DevicesRounded',
      '@mui/icons-material/DownloadRounded',
      '@mui/icons-material/ExpandMoreRounded',
      '@mui/icons-material/FilterAltRounded',
      '@mui/icons-material/GridViewRounded',
      '@mui/icons-material/GroupsRounded',
      '@mui/icons-material/HubRounded',
      '@mui/icons-material/InfoOutlined',
      '@mui/icons-material/Inventory2Rounded',
      '@mui/icons-material/KeyRounded',
      '@mui/icons-material/ManageAccountsRounded',
      '@mui/icons-material/MoreVertRounded',
      '@mui/icons-material/PeopleAltRounded',
      '@mui/icons-material/PeopleRounded',
      '@mui/icons-material/PersonAddAlt1Rounded',
      '@mui/icons-material/PersonOffRounded',
      '@mui/icons-material/PersonRounded',
      '@mui/icons-material/ScheduleRounded',
      '@mui/icons-material/SearchRounded',
      '@mui/icons-material/SecurityRounded',
      '@mui/icons-material/SystemUpdateAltRounded',
      '@mui/icons-material/VerifiedUserRounded',
      '@mui/icons-material/ViewColumnRounded',
      '@mui/icons-material/ViewListRounded',
      '@mui/icons-material/WarningAmberRounded',
      '@mui/material',
      '@mui/material/styles',
      'react',
      'react/jsx-dev-runtime',
      'react/jsx-runtime',
      'react-dom',
      'react-dom/client',
      'react-router',
      'react-router-dom',
    ],
  },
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
