import {
  Box,
  TextField,
  Typography,
} from '@mui/material'

type Props = {
  value: string
  disabled: boolean
  onChange:
    (
      value: string,
    ) => void
}

export default function ArtifactDefinitionAdvancedEvidenceMetadata(
  {
    value,
    disabled,
    onChange,
  }: Props,
) {
  return (
    <Box
      component="details"
      sx={{
        mt: 2,
        border: 1,
        borderColor: 'divider',
        borderRadius: 1.5,
        bgcolor: 'background.paper',
        '&[open]': {
          pb: 2,
        },
      }}
    >
      <Box
        component="summary"
        sx={{
          cursor: 'pointer',
          px: 2,
          py: 1.5,
          userSelect: 'none',
          '&::marker': {
            color: 'text.secondary',
          },
        }}
      >
        <Typography
          component="span"
          variant="body2"
          sx={{
            fontWeight: 700,
          }}
        >
          Advanced evidence metadata
        </Typography>

        <Typography
          component="span"
          variant="caption"
          color="text.secondary"
          sx={{
            ml: 1,
          }}
        >
          Optional structured metadata for
          evidence processing and integrations
        </Typography>
      </Box>

      <Box
        sx={{
          px: 2,
        }}
      >
        <TextField
          label="Expected evidence metadata JSON"
          value={value}
          disabled={disabled}
          onChange={
            event =>
              onChange(
                event.target.value,
              )
          }
          fullWidth
          multiline
          minRows={4}
          helperText="Advanced JSON metadata expected from evidence collected for this definition."
        />
      </Box>
    </Box>
  )
}
