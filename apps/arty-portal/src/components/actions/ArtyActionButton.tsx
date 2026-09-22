import { forwardRef, useId, type ReactNode } from 'react'
import { Box, Button, Tooltip, type ButtonProps } from '@mui/material'
import AddRoundedIcon from '@mui/icons-material/AddRounded'
import ArrowBackRoundedIcon from '@mui/icons-material/ArrowBackRounded'
import ArrowForwardRoundedIcon from '@mui/icons-material/ArrowForwardRounded'
import CheckRoundedIcon from '@mui/icons-material/CheckRounded'
import CloseRoundedIcon from '@mui/icons-material/CloseRounded'
import DeleteOutlineRoundedIcon from '@mui/icons-material/DeleteOutlineRounded'
import EditRoundedIcon from '@mui/icons-material/EditRounded'
import RefreshRoundedIcon from '@mui/icons-material/RefreshRounded'
import SaveRoundedIcon from '@mui/icons-material/SaveRounded'
import SettingsRoundedIcon from '@mui/icons-material/SettingsRounded'
import SyncRoundedIcon from '@mui/icons-material/SyncRounded'
import VisibilityOutlinedIcon from '@mui/icons-material/VisibilityOutlined'
import WarningAmberRoundedIcon from '@mui/icons-material/WarningAmberRounded'
import {
  artyActionDefinitions, artyActionSx, type ArtyActionIntent, type ArtyActionVariant,
} from './artyActionTokens'

export type ArtyActionButtonProps = Omit<ButtonProps, 'color' | 'variant' | 'href' | 'children'> & {
  intent: ArtyActionIntent
  children: ReactNode
  variant?: ArtyActionVariant
  disabledReason?: string
  tooltip?: string
}

function actionIcon(intent: ArtyActionIntent) {
  switch (intent) {
    case 'create': return <AddRoundedIcon />
    case 'save': return <SaveRoundedIcon />
    case 'edit': return <EditRoundedIcon />
    case 'approve':
    case 'confirm': return <CheckRoundedIcon />
    case 'decline':
    case 'reject':
    case 'cancel': return <CloseRoundedIcon />
    case 'delete': return <DeleteOutlineRoundedIcon />
    case 'back': return <ArrowBackRoundedIcon />
    case 'navigate': return <ArrowForwardRoundedIcon />
    case 'refresh': return <RefreshRoundedIcon />
    case 'sync': return <SyncRoundedIcon />
    case 'warning':
    case 'exception': return <WarningAmberRoundedIcon />
    case 'view':
    case 'open': return <VisibilityOutlinedIcon />
    case 'settings': return <SettingsRoundedIcon />
    default: return undefined
  }
}

const ArtyActionButton = forwardRef<HTMLButtonElement, ArtyActionButtonProps>(
  function ArtyActionButton({
    intent, children, disabled = false, loading = false, disabledReason,
    tooltip, variant = artyActionDefinitions[intent].variant, sx = [],
    startIcon, type = 'button', ...props
  }, ref) {
    const reasonId = useId()
    const explanation = disabled && disabledReason ? disabledReason : tooltip
    const button = (
      <Button
        {...props}
        ref={ref}
        type={type}
        variant={variant}
        disabled={disabled}
        loading={loading}
        loadingPosition="start"
        startIcon={startIcon ?? actionIcon(intent)}
        aria-busy={loading || undefined}
        aria-describedby={[
          props['aria-describedby'],
          disabled && disabledReason ? reasonId : undefined,
        ].filter(Boolean).join(' ') || undefined}
        data-action-intent={intent}
        sx={[
          ...(Array.isArray(sx) ? sx : [sx]),
          theme => artyActionSx(theme, intent, variant),
        ]}
      >
        {children}
      </Button>
    )

    if (!explanation) return button

    return (
      <Tooltip title={explanation} describeChild>
        <Box
          component="span"
          tabIndex={disabled ? 0 : undefined}
          role={disabled ? 'group' : undefined}
          aria-label={disabled ? `${typeof children === 'string' ? children : 'Action'} unavailable` : undefined}
          aria-describedby={disabled && disabledReason ? reasonId : undefined}
          sx={theme => ({
            display: 'inline-flex', minWidth: 0,
            width: props.fullWidth ? '100%' : undefined,
            '&:focus-visible': { outline: `3px solid ${artyActionSx(theme, intent, variant).color}`, outlineOffset: 3 },
          })}
        >
          {button}
          {disabled && disabledReason && (
            <Box component="span" id={reasonId} sx={{
              position: 'absolute', width: 1, height: 1, overflow: 'hidden',
              clipPath: 'inset(50%)', whiteSpace: 'nowrap',
            }}>
              {disabledReason}
            </Box>
          )}
        </Box>
      </Tooltip>
    )
  },
)

export default ArtyActionButton
