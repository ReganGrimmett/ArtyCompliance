import {
  Button,
} from '@mui/material'

import HubRoundedIcon
  from '@mui/icons-material/HubRounded'

type Props = {
  onOpen: () => void
  disabled?: boolean
}

export default function AssessmentControlMapLauncher({
  onOpen,
  disabled = false,
}: Props) {
  return (
    <Button
      variant="contained"
      startIcon={
        <HubRoundedIcon />
      }
      disabled={
        disabled
      }
      onClick={
        onOpen
      }
      aria-label="Open Assessment Control Map"
      sx={{
        position:
          'fixed',
        right: {
          xs:
            16,
          sm:
            24,
          lg:
            32,
        },
        bottom: {
          xs:
            16,
          sm:
            24,
        },
        zIndex:
          theme =>
            theme.zIndex.speedDial,
        borderRadius:
          999,
        minHeight:
          46,
        px:
          2,
        fontWeight:
          700,
        textTransform:
          'none',
        boxShadow:
          4,
      }}
    >
      Control Map
    </Button>
  )
}