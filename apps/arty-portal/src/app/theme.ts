import { alpha, createTheme } from '@mui/material/styles'

export type ArtyThemeMode = 'light' | 'dark'

export function createArtyTheme(mode: ArtyThemeMode) {
  const dark = mode === 'dark'

  return createTheme({
    palette: {
      mode,
      primary: {
        main: dark ? '#8B9CFF' : '#5367F8',
        light: dark ? '#AEB9FF' : '#7888FF',
        dark: dark ? '#6677E8' : '#3D4CD8',
      },
      secondary: {
        main: dark ? '#56D9C6' : '#139F91',
      },
      background: {
        default: dark ? '#090D18' : '#F5F7FC',
        paper: dark ? '#111726' : '#FFFFFF',
      },
      text: {
        primary: dark ? '#F7F8FC' : '#172033',
        secondary: dark ? '#949DB2' : '#68738A',
      },
      divider: dark
        ? 'rgba(255,255,255,0.08)'
        : 'rgba(18,32,58,0.08)',
    },

    shape: {
      borderRadius: 14,
    },

    typography: {
      fontFamily:
        'Inter, "Segoe UI", system-ui, -apple-system, BlinkMacSystemFont, sans-serif',

      h1: {
        fontWeight: 750,
        letterSpacing: '-0.04em',
      },

      h4: {
        fontWeight: 750,
        letterSpacing: '-0.03em',
      },

      h5: {
        fontWeight: 700,
        letterSpacing: '-0.025em',
      },

      h6: {
        fontWeight: 700,
        letterSpacing: '-0.02em',
      },

      button: {
        fontWeight: 650,
        textTransform: 'none',
      },
    },

    components: {
      MuiCssBaseline: {
        styleOverrides: {
          body: {
            backgroundImage: dark
              ? 'radial-gradient(circle at 50% -20%, rgba(83,103,248,0.12), transparent 35%)'
              : 'radial-gradient(circle at 50% -20%, rgba(83,103,248,0.08), transparent 35%)',
            backgroundAttachment: 'fixed',
          },
        },
      },

      MuiPaper: {
        styleOverrides: {
          root: {
            backgroundImage: 'none',
            border:
              `1px solid ${
                dark
                  ? 'rgba(255,255,255,0.07)'
                  : 'rgba(18,32,58,0.07)'
              }`,
          },
        },
      },

      MuiButton: {
        defaultProps: {
          disableElevation: true,
        },
        styleOverrides: {
          root: {
            borderRadius: 11,
            paddingInline: 18,
            minHeight: 40,
          },
        },
      },

      MuiListItemButton: {
        styleOverrides: {
          root: {
            borderRadius: 11,
            marginBlock: 3,
          },
        },
      },

      MuiChip: {
        styleOverrides: {
          root: {
            borderRadius: 9,
            fontWeight: 600,
          },
        },
      },

      MuiTooltip: {
        styleOverrides: {
          tooltip: {
            borderRadius: 8,
          },
        },
      },

      MuiCard: {
        styleOverrides: {
          root: {
            boxShadow: dark
              ? '0 18px 60px rgba(0,0,0,0.18)'
              : '0 18px 60px rgba(32,47,84,0.06)',
          },
        },
      },

      MuiAppBar: {
        styleOverrides: {
          root: {
            backgroundImage: 'none',
            backdropFilter: 'blur(18px)',
            backgroundColor: alpha(
              dark ? '#090D18' : '#FFFFFF',
              0.82,
            ),
          },
        },
      },
    },
  })
}
