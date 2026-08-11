import { StrictMode } from 'react'
import {
  createRoot,
} from 'react-dom/client'
import {
  RouterProvider,
} from 'react-router-dom'
import {
  MsalProvider,
} from '@azure/msal-react'

import './index.css'

import { router } from './app/router'
import { ArtyThemeProvider } from './app/ThemeModeProvider'
import { ArtySessionProvider } from './auth/ArtySessionProvider'
import { msalInstance } from './auth/msal'

async function bootstrap() {
  await msalInstance.initialize()

  createRoot(
    document.getElementById('root')!,
  ).render(
    <StrictMode>
      <MsalProvider instance={msalInstance}>
        <ArtyThemeProvider>
          <ArtySessionProvider>
            <RouterProvider
              router={router}
            />
          </ArtySessionProvider>
        </ArtyThemeProvider>
      </MsalProvider>
    </StrictMode>,
  )
}

void bootstrap()
