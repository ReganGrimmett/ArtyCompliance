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

  return createTheme({    spacing: 6.5,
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
      borderRadius: 14,
    },

    typography: {
      fontFamily:
        'Inter, "Segoe UI", system-ui, -apple-system, BlinkMacSystemFont, sans-serif',

      fontSize: 14,

      h1: {
        fontWeight: 800,
        fontSize:
          'clamp(2.1rem, 1.7rem + 1.5vw, 3.6rem)',
        lineHeight: 1.04,
        letterSpacing: '-0.045em',
      },

      h4: {
        fontWeight: 780,
        fontSize:
          'clamp(1.65rem, 1.45rem + 0.6vw, 2.25rem)',
        lineHeight: 1.12,
        letterSpacing: '-0.035em',
      },

      h5: {
        fontWeight: 740,
        fontSize:
          'clamp(1.2rem, 1.08rem + 0.32vw, 1.5rem)',
        lineHeight: 1.2,
        letterSpacing: '-0.025em',
      },

      h6: {
        fontWeight: 720,
        fontSize:
          'clamp(0.98rem, 0.94rem + 0.14vw, 1.12rem)',
        lineHeight: 1.3,
        letterSpacing: '-0.018em',
      },

      body1: {
        fontSize:
          'clamp(0.9rem, 0.88rem + 0.08vw, 1rem)',
        lineHeight: 1.5,
      },

      body2: {
        fontSize:
          'clamp(0.84rem, 0.82rem + 0.06vw, 0.92rem)',
        lineHeight: 1.45,
      },

      subtitle1: {
        fontSize:
          'clamp(0.9rem, 0.88rem + 0.08vw, 1rem)',
        fontWeight: 650,
      },

      subtitle2: {
        fontSize:
          'clamp(0.82rem, 0.8rem + 0.06vw, 0.9rem)',
        fontWeight: 650,
      },

      button: {
        fontSize:
          'clamp(0.84rem, 0.82rem + 0.05vw, 0.92rem)',
        fontWeight: 680,
        textTransform: 'none',
      },

      caption: {
        fontSize:
          'clamp(0.74rem, 0.72rem + 0.05vw, 0.8rem)',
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
            borderRadius: 14,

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
            borderRadius: 10,

            paddingInline:
              'clamp(14px, 0.9vw, 20px)',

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
            marginBlock: 3,
          },
        },
      },

      MuiChip: {
        styleOverrides: {
          root: {
            borderRadius: 8,
            minHeight: 24,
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
            fontSize: '0.875rem',
            paddingBlock: 11,
          },
        },
      },

      MuiTabs: {
        styleOverrides: {
          root: {
            minHeight: 38,
          },
        },
      },

      MuiTab: {
        styleOverrides: {
          root: {
            minHeight: 38,
            padding: '7px 10px',
            fontSize: '0.84rem',
          },
        },
      },

      MuiMenuItem: {
        styleOverrides: {
          root: {
            minHeight: 34,
            paddingTop: 5,
            paddingBottom: 5,
          },
        },
      },
      MuiTooltip: {
        styleOverrides: {
          tooltip: {
            borderRadius: 8,
            fontSize: '0.76rem',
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
