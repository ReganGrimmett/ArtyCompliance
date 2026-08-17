import {
  useMemo,
  useState,
} from 'react'

import {
  Box,
  ButtonBase,
  Chip,
  InputAdornment,
  MenuItem,
  Paper,
  Stack,
  TextField,
  Typography,
} from '@mui/material'

import SearchRoundedIcon from '@mui/icons-material/SearchRounded'

import type {
  ArtifactDefinitionRegistryState,
} from '../../services/api/artifactDefinitions'

import {
  artifactDefinitionDisplayName,
  filterArtifactDefinitions,
} from './artifactDefinitionLibraryModel'

type Props = {
  definitions:
    readonly ArtifactDefinitionRegistryState[]
  selectedDefinitionId:
    string | null
  busy: boolean
  onSelect:
    (
      definition:
        ArtifactDefinitionRegistryState,
    ) => void
}

function statusColor(
  status: string,
):
  | 'default'
  | 'success'
  | 'warning' {
  if (
    status.toLocaleLowerCase() ===
    'retired'
  ) {
    return 'default'
  }

  if (
    status.toLocaleLowerCase() ===
    'active'
  ) {
    return 'success'
  }

  return 'warning'
}

export default function ArtifactDefinitionLibrary(
  {
    definitions,
    selectedDefinitionId,
    busy,
    onSelect,
  }: Props,
) {
  const [
    query,
    setQuery,
  ] =
    useState('')

  const [
    status,
    setStatus,
  ] =
    useState('')

  const [
    sourceType,
    setSourceType,
  ] =
    useState('')

  const statuses =
    useMemo(
      () =>
        Array.from(
          new Set(
            definitions.map(
              definition =>
                definition.status,
            ),
          ),
        ).sort(),
      [
        definitions,
      ],
    )

  const sourceTypes =
    useMemo(
      () =>
        Array.from(
          new Set(
            definitions.map(
              definition =>
                definition.sourceType,
            ),
          ),
        ).sort(),
      [
        definitions,
      ],
    )

  const filteredDefinitions =
    useMemo(
      () =>
        filterArtifactDefinitions(
          definitions,
          {
            query,
            status,
            sourceType,
          },
        ),
      [
        definitions,
        query,
        sourceType,
        status,
      ],
    )

  return (
    <Stack spacing={2}>
      <Box
        sx={{
          display: 'grid',
          gridTemplateColumns: {
            xs: '1fr',
            md:
              'minmax(260px, 1fr) 190px 190px',
          },
          gap: 1.25,
        }}
      >
        <TextField
          size="small"
          label="Search definitions"
          value={query}
          onChange={
            event =>
              setQuery(
                event.target.value,
              )
          }
          slotProps={{
            input: {
              startAdornment: (
                <InputAdornment
                  position="start"
                >
                  <SearchRoundedIcon
                    fontSize="small"
                  />
                </InputAdornment>
              ),
            },
          }}
        />

        <TextField
          size="small"
          select
          label="Status"
          value={status}
          onChange={
            event =>
              setStatus(
                event.target.value,
              )
          }
        >
          <MenuItem value="">
            All statuses
          </MenuItem>

          {statuses.map(
            value => (
              <MenuItem
                key={value}
                value={value}
              >
                {value}
              </MenuItem>
            ),
          )}
        </TextField>

        <TextField
          size="small"
          select
          label="Source"
          value={sourceType}
          onChange={
            event =>
              setSourceType(
                event.target.value,
              )
          }
        >
          <MenuItem value="">
            All sources
          </MenuItem>

          {sourceTypes.map(
            value => (
              <MenuItem
                key={value}
                value={value}
              >
                {value}
              </MenuItem>
            ),
          )}
        </TextField>
      </Box>

      <Stack
        direction={{
          xs: 'column',
          sm: 'row',
        }}
        spacing={1}
        sx={{
          alignItems: {
            xs: 'flex-start',
            sm: 'center',
          },
          justifyContent:
            'space-between',
        }}
      >
        <Typography
          variant="body2"
          color="text.secondary"
        >
          {filteredDefinitions.length ===
          definitions.length
            ? `${definitions.length} definitions`
            : `${filteredDefinitions.length} of ${definitions.length} definitions`}
        </Typography>

        {(query ||
          status ||
          sourceType) && (
          <ButtonBase
            onClick={() => {
              setQuery('')
              setStatus('')
              setSourceType('')
            }}
            sx={{
              borderRadius: 1,
              px: 1,
              py: 0.5,
              color:
                'primary.main',
              fontSize:
                '0.8125rem',
              fontWeight: 650,
            }}
          >
            Clear filters
          </ButtonBase>
        )}
      </Stack>

      {filteredDefinitions.length ===
      0 ? (
        <Paper
          variant="outlined"
          sx={{
            px: 3,
            py: 5,
            textAlign: 'center',
          }}
        >
          <Typography
            sx={{
              fontWeight: 700,
            }}
          >
            No matching definitions
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
            sx={{
              mt: 0.5,
            }}
          >
            Adjust the search or
            filters to display more
            Artifact Definitions.
          </Typography>
        </Paper>
      ) : (
        <Box
          sx={{
            display: 'grid',
            gridTemplateColumns: {
              xs: '1fr',
              md:
                'repeat(2, minmax(0, 1fr))',
              xl:
                'repeat(3, minmax(0, 1fr))',
            },
            gap: 1.25,
          }}
        >
          {filteredDefinitions.map(
            definition => {
              const selected =
                definition.id ===
                selectedDefinitionId

              return (
                <Paper
                  key={definition.id}
                  variant="outlined"
                  sx={{
                    overflow: 'hidden',
                    borderColor:
                      selected
                        ? 'primary.main'
                        : 'divider',
                    bgcolor:
                      selected
                        ? 'action.selected'
                        : 'background.paper',
                    transition:
                      theme =>
                        theme.transitions
                          .create(
                            [
                              'border-color',
                              'background-color',
                              'box-shadow',
                            ],
                            {
                              duration:
                                theme
                                  .transitions
                                  .duration
                                  .shortest,
                            },
                          ),
                    '&:hover': {
                      borderColor:
                        'primary.main',
                      boxShadow: 1,
                    },
                  }}
                >
                  <ButtonBase
                    disabled={busy}
                    onClick={() =>
                      onSelect(
                        definition,
                      )
                    }
                    sx={{
                      width: '100%',
                      height: '100%',
                      display: 'block',
                      textAlign: 'left',
                      p: 2,
                    }}
                  >
                    <Stack
                      spacing={1.25}
                    >
                      <Stack
                        direction="row"
                        spacing={1}
                        sx={{
                          alignItems:
                            'flex-start',
                          justifyContent:
                            'space-between',
                        }}
                      >
                        <Box
                          sx={{
                            minWidth: 0,
                          }}
                        >
                          <Typography
                            sx={{
                              fontWeight:
                                750,
                              lineHeight:
                                1.3,
                            }}
                          >
                            {artifactDefinitionDisplayName(
                              definition.key,
                            )}
                          </Typography>

                          <Typography
                            variant="caption"
                            color="text.secondary"
                          >
                            {definition.sourceType}
                          </Typography>
                        </Box>

                        <Chip
                          size="small"
                          color={
                            statusColor(
                              definition.status,
                            )
                          }
                          variant={
                            definition.status
                              .toLocaleLowerCase() ===
                            'active'
                              ? 'filled'
                              : 'outlined'
                          }
                          label={
                            definition.status
                          }
                        />
                      </Stack>

                      <Stack
                        direction="row"
                        spacing={0.75}
                        useFlexGap
                        sx={{
                          flexWrap:
                            'wrap',
                        }}
                      >
                        {definition
                          .currentPublishedVersionNumber !==
                          null && (
                          <Chip
                            size="small"
                            variant="outlined"
                            label={
                              `Published v${definition.currentPublishedVersionNumber}`
                            }
                          />
                        )}

                        {definition
                          .draftBaseVersionNumber !==
                          null && (
                          <Chip
                            size="small"
                            variant="outlined"
                            label={
                              `Draft from v${definition.draftBaseVersionNumber}`
                            }
                          />
                        )}

                        {definition
                          .currentPublishedVersionNumber ===
                          null &&
                          definition
                            .draftBaseVersionNumber ===
                            null && (
                          <Chip
                            size="small"
                            variant="outlined"
                            label="Not published"
                          />
                        )}
                      </Stack>
                    </Stack>
                  </ButtonBase>
                </Paper>
              )
            },
          )}
        </Box>
      )}
    </Stack>
  )
}
