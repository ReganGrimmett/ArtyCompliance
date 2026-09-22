import { getContrastRatio, type Theme } from '@mui/material/styles'

export const artyActionIntents = [
  'primary', 'save', 'create', 'edit', 'approve', 'confirm', 'decline',
  'reject', 'delete', 'navigate', 'back', 'refresh', 'sync', 'warning',
  'exception', 'neutral', 'cancel', 'view', 'open', 'settings',
] as const

export type ArtyActionIntent = (typeof artyActionIntents)[number]
export type ArtyActionVariant = 'contained' | 'outlined' | 'text'
type Family = 'primary' | 'secondary' | 'success' | 'error' | 'warning' | 'info' | 'neutral'
type ActionDefinition = Readonly<{ family: Family; variant: ArtyActionVariant }>

export const artyActionDefinitions: Readonly<Record<ArtyActionIntent, ActionDefinition>> = Object.freeze({
  primary: { family: 'primary', variant: 'contained' },
  save: { family: 'primary', variant: 'contained' },
  create: { family: 'primary', variant: 'contained' },
  edit: { family: 'primary', variant: 'outlined' },
  approve: { family: 'success', variant: 'contained' },
  confirm: { family: 'success', variant: 'contained' },
  decline: { family: 'error', variant: 'contained' },
  reject: { family: 'error', variant: 'contained' },
  delete: { family: 'error', variant: 'contained' },
  navigate: { family: 'secondary', variant: 'outlined' },
  back: { family: 'secondary', variant: 'outlined' },
  refresh: { family: 'warning', variant: 'outlined' },
  sync: { family: 'info', variant: 'contained' },
  warning: { family: 'warning', variant: 'contained' },
  exception: { family: 'warning', variant: 'contained' },
  neutral: { family: 'neutral', variant: 'outlined' },
  cancel: { family: 'neutral', variant: 'outlined' },
  view: { family: 'primary', variant: 'outlined' },
  open: { family: 'primary', variant: 'outlined' },
  settings: { family: 'secondary', variant: 'outlined' },
})

type ActionState = Readonly<{ foreground: string; background: string; border: string }>

/** Presentation only: permissions and mutation authorization remain with each caller. */
export function artyActionTokens(
  theme: Theme,
  intent: ArtyActionIntent,
  variant: ArtyActionVariant = artyActionDefinitions[intent].variant,
) {
  const definition = artyActionDefinitions[intent]
  const surface = theme.palette.background.paper
  const dark = theme.palette.mode === 'dark'
  const family = definition.family === 'neutral' ? null : theme.palette[definition.family]
  const neutral = dark ? theme.palette.grey[300] : theme.palette.grey[800]
  const main = family?.main ?? neutral
  const hover = family?.[dark ? 'light' : 'dark'] ?? neutral
  const pressed = family?.dark ?? neutral
  const candidates = [main, family?.[dark ? 'light' : 'dark'], theme.palette.text.primary]
  const outline = candidates.find(value => value && getContrastRatio(value, surface) >= 4.5)
    ?? theme.palette.text.primary

  const textOn = (background: string) => {
    const { black, white } = theme.palette.common
    return getContrastRatio(black, background) >= getContrastRatio(white, background) ? black : white
  }
  const state = (background: string): ActionState => variant === 'contained'
    ? { foreground: textOn(background), background, border: background }
    : { foreground: outline, background: surface, border: outline }

  return {
    family: definition.family,
    variant,
    default: state(main),
    hover: state(hover),
    pressed: state(pressed),
    focus: outline,
    disabled: {
      foreground: theme.palette.text.secondary,
      background: theme.palette.background.default,
      border: theme.palette.divider,
    },
  } as const
}

export function artyActionSx(theme: Theme, intent: ArtyActionIntent, variant: ArtyActionVariant) {
  const tokens = artyActionTokens(theme, intent, variant)
  return {
    minHeight: 44,
    fontSize: '0.9375rem',
    lineHeight: 1.35,
    fontWeight: 650,
    textTransform: 'none' as const,
    whiteSpace: 'normal' as const,
    overflowWrap: 'anywhere' as const,
    color: tokens.default.foreground,
    backgroundColor: tokens.default.background,
    border: '1px solid',
    borderColor: tokens.default.border,
    '&:hover': {
      color: tokens.hover.foreground,
      backgroundColor: tokens.hover.background,
      borderColor: tokens.hover.border,
      boxShadow: `inset 0 0 0 1px ${tokens.hover.border}`,
    },
    '&:active': {
      color: tokens.pressed.foreground,
      backgroundColor: tokens.pressed.background,
      borderColor: tokens.pressed.border,
      boxShadow: `inset 0 0 0 2px ${tokens.pressed.border}`,
    },
    '&.Mui-focusVisible, &:focus-visible': {
      outline: `3px solid ${tokens.focus}`,
      outlineOffset: 3,
    },
    '&.Mui-disabled': {
      color: tokens.disabled.foreground,
      backgroundColor: tokens.disabled.background,
      borderColor: tokens.disabled.border,
      boxShadow: 'none',
    },
  }
}
