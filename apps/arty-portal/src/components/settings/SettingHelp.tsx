import { useId, useState } from 'react'
import {
  Box, Dialog, DialogActions, DialogContent, DialogTitle, IconButton, Tooltip, Typography,
} from '@mui/material'
import InfoOutlinedIcon from '@mui/icons-material/InfoOutlined'
import ArtyActionButton from '../actions/ArtyActionButton'
import { artyActionTokens } from '../actions/artyActionTokens'

export type SettingHelpMetadata = Readonly<{
  name: string
  description: string
  controls: string
  scope: string
  expectedBehavior: string
  example: string
  defaultBehavior?: string
  consequence?: string
}>

export default function SettingHelp({ metadata }: { metadata: SettingHelpMetadata }) {
  const [open, setOpen] = useState(false)
  const id = useId()
  const titleId = `${id}-title`
  const descriptionId = `${id}-description`
  const rows = [
    ['Controls', metadata.controls],
    ['Scope', metadata.scope],
    ['Expected behavior', metadata.expectedBehavior],
    ['Example', metadata.example],
    ['Default behavior', metadata.defaultBehavior],
    ['Before changing this setting', metadata.consequence],
  ].filter((entry): entry is [string, string] => Boolean(entry[1]))

  return (
    <>
      <Tooltip title={`About ${metadata.name}`}>
        <IconButton
          type="button"
          aria-label={`About ${metadata.name}`}
          aria-haspopup="dialog"
          aria-expanded={open}
          aria-controls={open ? id : undefined}
          onClick={() => setOpen(true)}
          sx={theme => ({
            flexShrink: 0, minWidth: 44, minHeight: 44,
            color: artyActionTokens(theme, 'view').default.foreground,
            '&:focus-visible, &.Mui-focusVisible': {
              outline: `3px solid ${artyActionTokens(theme, 'view').focus}`,
              outlineOffset: 3,
            },
          })}
        >
          <InfoOutlinedIcon />
        </IconButton>
      </Tooltip>
      <Dialog
        id={id}
        open={open}
        onClose={() => setOpen(false)}
        aria-labelledby={titleId}
        aria-describedby={descriptionId}
        maxWidth="sm"
        fullWidth
      >
        <DialogTitle id={titleId}>{metadata.name}</DialogTitle>
        <DialogContent dividers>
          <Typography id={descriptionId}>{metadata.description}</Typography>
          <Box component="dl" sx={{ m: 0, mt: 2 }}>
            {rows.map(([label, value]) => (
              <Box key={label} sx={{ mb: 2, overflowWrap: 'anywhere' }}>
                <Typography component="dt" sx={{ fontWeight: 700 }}>{label}</Typography>
                <Typography component="dd" color="text.secondary" sx={{ m: 0, mt: 0.5 }}>
                  {value}
                </Typography>
              </Box>
            ))}
          </Box>
        </DialogContent>
        <DialogActions>
          <ArtyActionButton intent="neutral" autoFocus onClick={() => setOpen(false)}>
            Close
          </ArtyActionButton>
        </DialogActions>
      </Dialog>
    </>
  )
}
