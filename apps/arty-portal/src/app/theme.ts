import {
  alpha,
  createTheme,
} from '@mui/material/styles'

export type ArtyThemeMode =
  'light' | 'dark'

export function createArtyTheme(
  mode: ArtyThemeMode,
) {
  const dark = mode === 'dark'

  return createTheme({
    palette: {
      mode,

      primary: {
        main: dark
          ? '#8B9CFF'
          : '#5367F8',
        light: dark
          ? '#AEB9FF'
          : '#7888FF',
        dark: dark
          ? '#6677E8'
          : '#3D4CD8',
      },

      secondary: {
        main: dark
          ? '#56D9C6'
          : '#139F91',
      },

      background: {
        default: dark
          ? '#090D18'
          : '#F5F7FC',

        paper: dark
          ? '#111726'
          : '#FFFFFF',
      },

      text: {
        primary: dark
          ? '#F7F8FC'
          : '#172033',

        secondary: dark
          ? '#A6AEC0'
          : '#68738A',
      },

      divider: dark
        ? 'rgba(255,255,255,0.08)'
        : 'rgba(18,32,58,0.08)',
    },

    shape: {
      borderRadius: 16,
    },

    typography: {
      fontFamily:
        'Inter, "Segoe UI", system-ui, -apple-system, BlinkMacSystemFont, sans-serif',

      fontSize: 15,

      h1: {
        fontWeight: 800,
        fontSize:
          'clamp(2.6rem, 2rem + 2vw, 4.5rem)',
        lineHeight: 1.04,
        letterSpacing: '-0.045em',
      },

      h4: {
        fontWeight: 780,
        fontSize:
          'clamp(2rem, 1.65rem + 0.9vw, 2.85rem)',
        lineHeight: 1.12,
        letterSpacing: '-0.035em',
      },

      h5: {
        fontWeight: 740,
        fontSize:
          'clamp(1.4rem, 1.2rem + 0.45vw, 1.85rem)',
        lineHeight: 1.2,
        letterSpacing: '-0.025em',
      },

      h6: {
        fontWeight: 720,
        fontSize:
          'clamp(1.08rem, 1rem + 0.2vw, 1.28rem)',
        lineHeight: 1.3,
        letterSpacing: '-0.018em',
      },

      body1: {
        fontSize:
          'clamp(1rem, 0.96rem + 0.12vw, 1.1rem)',
        lineHeight: 1.6,
      },

      body2: {
        fontSize:
          'clamp(0.92rem, 0.89rem + 0.1vw, 1rem)',
        lineHeight: 1.55,
      },

      subtitle1: {
        fontSize:
          'clamp(1rem, 0.96rem + 0.12vw, 1.1rem)',
        fontWeight: 650,
      },

      subtitle2: {
        fontSize:
          'clamp(0.9rem, 0.87rem + 0.1vw, 0.98rem)',
        fontWeight: 650,
      },

      button: {
        fontSize:
          'clamp(0.92rem, 0.89rem + 0.08vw, 1rem)',
        fontWeight: 680,
        textTransform: 'none',
      },

      caption: {
        fontSize:
          'clamp(0.78rem, 0.76rem + 0.08vw, 0.86rem)',
      },
    },

    components: {
      MuiCssBaseline: {
        styleOverrides: {
          body: {
            backgroundImage: dark
              ? 'radial-gradient(circle at 50% -20%, rgba(83,103,248,0.12), transparent 35%)'
              : 'radial-gradient(circle at 50% -20%, rgba(83,103,248,0.08), transparent 35%)',

            backgroundAttachment:
              'fixed',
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

      MuiCard: {
        styleOverrides: {
          root: {
            borderRadius: 18,

            boxShadow: dark
              ? '0 18px 60px rgba(0,0,0,0.18)'
              : '0 18px 60px rgba(32,47,84,0.065)',
          },
        },
      },

      MuiButton: {
        defaultProps: {
          disableElevation: true,
        },

        styleOverrides: {
          root: {
            borderRadius: 12,

            paddingInline:
              'clamp(18px, 1.2vw, 24px)',

            minHeight:
              'clamp(44px, 3vw, 50px)',
          },
        },
      },

      MuiIconButton: {
        styleOverrides: {
          root: {
            minWidth: 42,
            minHeight: 42,
          },
        },
      },

      MuiListItemButton: {
        styleOverrides: {
          root: {
            borderRadius: 12,
            marginBlock: 3,
          },
        },
      },

      MuiChip: {
        styleOverrides: {
          root: {
            borderRadius: 9,
            minHeight: 28,
            fontWeight: 650,
          },
        },
      },

      MuiInputBase: {
        styleOverrides: {
          root: {
            minHeight: 44,
          },
        },
      },

      MuiTableCell: {
        styleOverrides: {
          root: {
            fontSize: '0.95rem',
            paddingBlock: 15,
          },
        },
      },

      MuiTooltip: {
        styleOverrides: {
          tooltip: {
            borderRadius: 9,
            fontSize: '0.82rem',
          },
        },
      },

      MuiAppBar: {
        styleOverrides: {
          root: {
            backgroundImage: 'none',

            backdropFilter:
              'blur(18px)',

            backgroundColor:
              alpha(
                dark
                  ? '#090D18'
                  : '#FFFFFF',
                0.84,
              ),
          },
        },
      },
    },
  })
}
