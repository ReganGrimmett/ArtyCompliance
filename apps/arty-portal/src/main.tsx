import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { ThemeProvider } from '@mui/material/styles'
import CssBaseline from '@mui/material/CssBaseline'
import { RouterProvider } from 'react-router-dom'
import { MsalProvider } from '@azure/msal-react'

import { theme } from './app/theme'
import { router } from './app/router'
import { msalInstance } from './auth/msal'

async function bootstrap() {
  await msalInstance.initialize()

  createRoot(
    document.getElementById('root')!,
  ).render(
    <StrictMode>
      <MsalProvider instance={msalInstance}>
        <ThemeProvider theme={theme}>
          <CssBaseline />
          <RouterProvider router={router} />
        </ThemeProvider>
      </MsalProvider>
    </StrictMode>,
  )
}

void bootstrap()
