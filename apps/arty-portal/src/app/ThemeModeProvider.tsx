import {
  useMemo,
  useState,
  type ReactNode,
} from 'react'

import {
  CssBaseline,
  ThemeProvider,
} from '@mui/material'

import {
  createArtyTheme,
  type ArtyThemeMode,
} from './theme'

import {
  ThemeModeContext,
} from './ThemeModeContext'

export function ArtyThemeProvider({
  children,
}: {
  children: ReactNode
}) {
  const [mode, setMode] =
    useState<ArtyThemeMode>(() => {
      const saved =
        localStorage.getItem('arty.theme')

      if (
        saved === 'light'
        || saved === 'dark'
      ) {
        return saved
      }

      return window.matchMedia(
        '(prefers-color-scheme: dark)',
      ).matches
        ? 'dark'
        : 'light'
    })

  const value = useMemo(
    () => ({
      mode,
      toggleMode: () => {
        setMode(current => {
          const next =
            current === 'light'
              ? 'dark'
              : 'light'

          localStorage.setItem(
            'arty.theme',
            next,
          )

          return next
        })
      },
    }),
    [mode],
  )

  const theme = useMemo(
    () => createArtyTheme(mode),
    [mode],
  )

  return (
    <ThemeModeContext.Provider
      value={value}
    >
      <ThemeProvider theme={theme}>
        <CssBaseline />
        {children}
      </ThemeProvider>
    </ThemeModeContext.Provider>
  )
}
