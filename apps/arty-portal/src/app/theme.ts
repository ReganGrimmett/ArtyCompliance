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
          ? '#BBC4D6'
          : '#5D687E',
      },

      divider: dark
        ? 'rgba(255,255,255,0.12)'
        : 'rgba(18,32,58,0.11)',

      action: {
        hover: dark
          ? 'rgba(139,156,255,0.08)'
          : 'rgba(83,103,248,0.055)',

        selected: dark
          ? 'rgba(139,156,255,0.14)'
          : 'rgba(83,103,248,0.10)',

        disabledOpacity: 0.48,
      },
    },

    shape: {
      borderRadius: 14,
    },

    typography: {
      fontFamily:
        'Inter, "Segoe UI", system-ui, -apple-system, BlinkMacSystemFont, sans-serif',

      fontSize: 14,

      h1: {
        fontWeight: 800,
        fontSize:
          'clamp(2.25rem, 1.9rem + 1.5vw, 3.5rem)',
        lineHeight: 1.05,
        letterSpacing: '-0.04em',
      },

      h4: {
        fontWeight: 780,
        fontSize:
          'clamp(1.65rem, 1.48rem + 0.55vw, 2.15rem)',
        lineHeight: 1.15,
        letterSpacing: '-0.03em',
      },

      h5: {
        fontWeight: 740,
        fontSize:
          'clamp(1.22rem, 1.13rem + 0.28vw, 1.52rem)',
        lineHeight: 1.22,
        letterSpacing: '-0.02em',
      },

      h6: {
        fontWeight: 720,
        fontSize:
          'clamp(1rem, 0.96rem + 0.13vw, 1.15rem)',
        lineHeight: 1.32,
        letterSpacing: '-0.015em',
      },

      body1: {
        fontSize:
          'clamp(0.91rem, 0.89rem + 0.07vw, 0.99rem)',
        lineHeight: 1.55,
      },

      body2: {
        fontSize:
          'clamp(0.84rem, 0.82rem + 0.07vw, 0.92rem)',
        lineHeight: 1.5,
      },

      subtitle1: {
        fontSize:
          'clamp(0.93rem, 0.9rem + 0.08vw, 1rem)',
        fontWeight: 650,
      },

      subtitle2: {
        fontSize:
          'clamp(0.84rem, 0.82rem + 0.06vw, 0.91rem)',
        fontWeight: 650,
      },

      button: {
        fontSize:
          'clamp(0.82rem, 0.8rem + 0.05vw, 0.9rem)',
        fontWeight: 680,
        textTransform: 'none',
      },

      caption: {
        fontSize:
          'clamp(0.72rem, 0.71rem + 0.04vw, 0.79rem)',
      },
    },

    components: {
      MuiCssBaseline: {
        styleOverrides: {
          body: {
            backgroundImage: dark
              ? 'radial-gradient(circle at 50% -20%, rgba(83,103,248,0.11), transparent 35%)'
              : 'radial-gradient(circle at 50% -20%, rgba(83,103,248,0.07), transparent 35%)',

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
                  ? 'rgba(255,255,255,0.08)'
                  : 'rgba(18,32,58,0.08)'
              }`,
          },
        },
      },

      MuiCard: {
        styleOverrides: {
          root: {
            borderRadius: 16,

            boxShadow: dark
              ? '0 12px 36px rgba(0,0,0,0.16)'
              : '0 12px 36px rgba(32,47,84,0.055)',
          },
        },
      },

      MuiCardContent: {
        styleOverrides: {
          root: {
            padding: 20,

            '&:last-child': {
              paddingBottom: 20,
            },
          },
        },
      },

      MuiButton: {
        defaultProps: {
          disableElevation: true,
        },

        styleOverrides: {
          root: {
            borderRadius: 10,

            paddingInline:
              'clamp(14px, 1vw, 20px)',

            minHeight:
              'clamp(38px, 2.4vw, 42px)',
          },
        },
      },

      MuiIconButton: {
        styleOverrides: {
          root: {
            minWidth: 38,
            minHeight: 38,
          },
        },
      },

      MuiListItemButton: {
        styleOverrides: {
          root: {
            borderRadius: 10,
            marginBlock: 2,
          },
        },
      },

      MuiChip: {
        styleOverrides: {
          root: {
            borderRadius: 8,
            minHeight: 26,
            fontWeight: 650,
          },
        },
      },

      MuiInputBase: {
        styleOverrides: {
          root: {
            minHeight: 40,
          },
        },
      },

      MuiTableCell: {
        styleOverrides: {
          root: {
            fontSize: '0.88rem',
            paddingBlock: 11,
          },
        },
      },

      MuiTooltip: {
        styleOverrides: {
          tooltip: {
            borderRadius: 8,
            fontSize: '0.78rem',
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
                0.9,
              ),

            borderBottom:
              `1px solid ${
                dark
                  ? 'rgba(255,255,255,0.08)'
                  : 'rgba(18,32,58,0.08)'
              }`,
          },
        },
      },
    },
  })
}
