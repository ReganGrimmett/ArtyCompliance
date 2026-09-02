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
import {
  EventType,
  type AuthenticationResult,
} from '@azure/msal-browser'

import './index.css'

import { router } from './app/router'
import { ArtyThemeProvider } from './app/ThemeModeProvider'
import { ArtySessionProvider } from './auth/ArtySessionProvider'
import { DeveloperViewModeProvider } from './features/shared/enterprise/hooks/useDeveloperViewMode'
import { msalInstance } from './auth/msal'

async function bootstrap() {
  await msalInstance.initialize()

  const cachedAccounts =
    msalInstance.getAllAccounts()

  if (
    !msalInstance.getActiveAccount() &&
    cachedAccounts.length === 1
  ) {
    msalInstance.setActiveAccount(
      cachedAccounts[0],
    )
  }

  msalInstance.addEventCallback(
    event => {
      if (
        event.eventType !==
        EventType.LOGIN_SUCCESS
      ) {
        return
      }

      const result = event.payload as AuthenticationResult

      if (result.account) {
        msalInstance.setActiveAccount(
          result.account,
        )
      }
    },
  )

  createRoot(
    document.getElementById('root')!,
  ).render(
    <StrictMode>
      <MsalProvider instance={msalInstance}>
        <ArtyThemeProvider>
          <DeveloperViewModeProvider>
            <ArtySessionProvider>
              <RouterProvider
                router={router}
              />
            </ArtySessionProvider>
          </DeveloperViewModeProvider>
        </ArtyThemeProvider>
      </MsalProvider>
    </StrictMode>,
  )
}

void bootstrap()
