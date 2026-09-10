import {
  Box,
  Button,
  Checkbox,
  FormControlLabel,
  IconButton,
  Paper,
  Stack,
  TextField,
  Tooltip,
  Typography,
} from '@mui/material'

import CloseRoundedIcon
  from '@mui/icons-material/CloseRounded'

type Props = {
  open: boolean

  query: string
  replacement: string
  matchCase: boolean

  matchCount: number
  currentIndex: number

  canReplace: boolean

  maximumQueryLength: number
  maximumReplacementLength: number

  onQueryChange: (
    value: string,
  ) => void

  onReplacementChange: (
    value: string,
  ) => void

  onMatchCaseChange: (
    value: boolean,
  ) => void

  onPrevious: () => void
  onNext: () => void

  onReplace: () => void
  onReplaceAll: () => void

  onClose: () => void
}

export default function GovernedRichTextFindReplacePanel({
  open,
  query,
  replacement,
  matchCase,
  matchCount,
  currentIndex,
  canReplace,
  maximumQueryLength,
  maximumReplacementLength,
  onQueryChange,
  onReplacementChange,
  onMatchCaseChange,
  onPrevious,
  onNext,
  onReplace,
  onReplaceAll,
  onClose,
}: Props) {
  if (!open) {
    return null
  }

  const hasMatches =
    matchCount >
    0

  const resultLabel =
    hasMatches
      ? `${
          currentIndex +
          1
        } of ${matchCount}`
      : query
        ? 'No matches'
        : 'Enter text to find'

  return (
    <Paper
      variant="outlined"
      square
      aria-label="Find and replace"
      sx={{
        borderLeft:
          0,
        borderRight:
          0,
        borderTop:
          0,
        px:
          1.5,
        py:
          1.25,
        bgcolor:
          'background.paper',
      }}
    >
      <Stack
        spacing={1}
      >
        <Stack
          direction="row"
          spacing={1}
          sx={{
            alignItems:
              'center',
            justifyContent:
              'space-between',
          }}
        >
          <Typography
            variant="subtitle2"
            sx={{
              fontWeight:
                800,
            }}
          >
            Find and Replace
          </Typography>

          <Tooltip
            title="Close find and replace"
          >
            <IconButton
              size="small"
              aria-label="Close find and replace"
              onClick={
                onClose
              }
            >
              <CloseRoundedIcon
                fontSize="small"
              />
            </IconButton>
          </Tooltip>
        </Stack>

        <Box
          sx={{
            display:
              'grid',
            gridTemplateColumns: {
              xs:
                '1fr',
              lg:
                'minmax(220px,1fr) minmax(220px,1fr) auto',
            },
            gap:
              1,
            alignItems:
              'start',
          }}
        >
          <TextField
            autoFocus
            size="small"
            label="Find"
            value={
              query
            }
            onChange={
              event =>
                onQueryChange(
                  event.target
                    .value
                    .slice(
                      0,
                      maximumQueryLength,
                    ),
                )
            }
            onKeyDown={
              event => {
                if (
                  event.key !==
                  'Enter'
                ) {
                  return
                }

                event.preventDefault()

                if (
                  event.shiftKey
                ) {
                  onPrevious()

                  return
                }

                onNext()
              }
            }
            slotProps={{
              htmlInput: {
                maxLength:
                  maximumQueryLength,
              },
            }}
            helperText="Enter: next · Shift+Enter: previous"
            fullWidth
          />

          <TextField
            size="small"
            label="Replace with"
            value={
              replacement
            }
            disabled={
              !canReplace
            }
            onChange={
              event =>
                onReplacementChange(
                  event.target
                    .value
                    .slice(
                      0,
                      maximumReplacementLength,
                    ),
                )
            }
            slotProps={{
              htmlInput: {
                maxLength:
                  maximumReplacementLength,
              },
            }}
            helperText={
              canReplace
                ? 'Plain-text replacement'
                : 'Replacement unavailable in read-only mode'
            }
            fullWidth
          />

          <Stack
            direction="row"
            spacing={0.75}
            sx={{
              alignItems:
                'center',
              flexWrap:
                'wrap',
              minHeight:
                40,
            }}
          >
            <Button
              size="small"
              variant="outlined"
              disabled={
                !hasMatches
              }
              onClick={
                onPrevious
              }
            >
              Previous
            </Button>

            <Button
              size="small"
              variant="outlined"
              disabled={
                !hasMatches
              }
              onClick={
                onNext
              }
            >
              Next
            </Button>

            <Button
              size="small"
              variant="outlined"
              disabled={
                !canReplace ||
                !hasMatches
              }
              onClick={
                onReplace
              }
            >
              Replace
            </Button>

            <Button
              size="small"
              variant="contained"
              disabled={
                !canReplace ||
                !hasMatches
              }
              onClick={
                onReplaceAll
              }
            >
              Replace All
            </Button>
          </Stack>
        </Box>

        <Stack
          direction={{
            xs:
              'column',
            sm:
              'row',
          }}
          spacing={1}
          sx={{
            alignItems: {
              sm:
                'center',
            },
            justifyContent:
              'space-between',
          }}
        >
          <FormControlLabel
            control={
              <Checkbox
                size="small"
                checked={
                  matchCase
                }
                onChange={
                  event =>
                    onMatchCaseChange(
                      event.target
                        .checked,
                    )
                }
              />
            }
            label="Match case"
          />

          <Typography
            variant="caption"
            color="text.secondary"
            role="status"
            aria-live="polite"
            sx={{
              fontWeight:
                700,
            }}
          >
            {resultLabel}
          </Typography>
        </Stack>
      </Stack>
    </Paper>
  )
}
