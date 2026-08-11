import {
  createContext,
  useContext,
} from 'react'

import type { ArtyThemeMode } from './theme'

export type ThemeModeContextValue = {
  mode: ArtyThemeMode
  toggleMode: () => void
}

export const ThemeModeContext =
  createContext<ThemeModeContextValue | undefined>(
    undefined,
  )

export function useArtyTheme() {
  const context =
    useContext(ThemeModeContext)

  if (!context) {
    throw new Error(
      'useArtyTheme must be used inside ArtyThemeProvider.',
    )
  }

  return context
}
