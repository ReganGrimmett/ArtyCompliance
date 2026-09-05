import CloseRoundedIcon from '@mui/icons-material/CloseRounded'

import {
  Box,
  Button,
  Checkbox,
  FormControl,
  IconButton,
  InputLabel,
  ListItemText,
  MenuItem,
  Paper,
  Select,
  Stack,
  TextField,
  Tooltip,
} from '@mui/material'

import type {
  SelectChangeEvent,
} from '@mui/material/Select'

import type {
  ArtifactApplicabilityDefinition,
} from '../../../../services/api/artifactApplicabilityConfiguration'

import {
  setArtifactApplicabilityFilter,
} from './ArtifactInventoryFilterModel'

import type {
  ArtifactAssessmentUsageFilter,
  ArtifactInventoryFilterOptions,
  ArtifactUpdatedRange,
  OrganizationArtifactFilters,
} from './ArtifactInventoryFilterModel'

type Props = {
  filters:
    OrganizationArtifactFilters
  options:
    ArtifactInventoryFilterOptions
  applicabilityDefinitions:
    readonly ArtifactApplicabilityDefinition[]
  onChange:
    (
      value:
        OrganizationArtifactFilters,
    ) => void
  onClear:
    () => void
  onClose:
    () => void
}

function selectedApplicabilityValues(
  filters:
    OrganizationArtifactFilters,
  definitionStableKey: string,
) {
  return (
    filters.applicability?.[
      definitionStableKey
    ] ??
    []
  )
}

export default function ArtifactInventoryFilters(
  props: Props,
) {
  const frameworkAvailable =
    props.options.frameworks.length >
    0

  const applicabilityDefinitions =
    props.applicabilityDefinitions
      .filter(
        definition =>
          definition.isActive &&
          !definition.isArchived,
      )
      .map(
        definition => ({
          ...definition,
          values:
            definition.values.filter(
              value =>
                value.isActive &&
                !value.isArchived,
            ),
        }),
      )

  function updateApplicability(
    definitionStableKey: string,
    valueStableKeys:
      readonly string[],
  ) {
    props.onChange(
      setArtifactApplicabilityFilter(
        props.filters,
        definitionStableKey,
        valueStableKeys,
      ),
    )
  }

  function handleMultipleApplicabilityChange(
    definitionStableKey: string,
    event:
      SelectChangeEvent<string[]>,
  ) {
    const raw =
      event.target.value

    const values =
      typeof raw ===
        'string'
        ? raw
            .split(',')
            .filter(Boolean)
        : raw

    updateApplicability(
      definitionStableKey,
      values,
    )
  }

  return (
    <Paper
      variant="outlined"
      sx={{
        p:
          1.5,
        borderRadius:
          2,
      }}
    >
      <Stack
        direction={{
          xs:
            'column',
          xl:
            'row',
        }}
        spacing={1.25}
        sx={{
          alignItems: {
            xs:
              'stretch',
            xl:
              'flex-start',
          },
        }}
      >
        <Box
          sx={{
            display:
              'grid',
            gridTemplateColumns: {
              xs:
                '1fr',
              sm:
                'repeat(2,minmax(0,1fr))',
              lg:
                'repeat(auto-fit,minmax(175px,1fr))',
            },
            gap:
              1.25,
            flex:
              1,
            minWidth:
              0,
          }}
        >
          <TextField
            select
            size="small"
            label="Status"
            value={
              props.filters.status ??
              ''
            }
            onChange={
              event =>
                props.onChange({
                  ...props.filters,
                  status:
                    event.target.value ||
                    undefined,
                })
            }
          >
            <MenuItem value="">
              All statuses
            </MenuItem>

            {props.options.statuses.map(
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
            select
            size="small"
            label="Type"
            value={
              props.filters.artifactType ??
              ''
            }
            onChange={
              event =>
                props.onChange({
                  ...props.filters,
                  artifactType:
                    event.target.value ||
                    undefined,
                })
            }
          >
            <MenuItem value="">
              All types
            </MenuItem>

            {props.options.artifactTypes.map(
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

          <Tooltip
            title={
              frameworkAvailable
                ? ''
                : 'No mapped Framework values are available in the current Organization Artifact projection.'
            }
            disableHoverListener={
              frameworkAvailable
            }
          >
            <TextField
              select
              disabled={
                !frameworkAvailable
              }
              size="small"
              label="Framework"
              value={
                props.filters.framework ??
                ''
              }
              onChange={
                event =>
                  props.onChange({
                    ...props.filters,
                    framework:
                      event.target.value ||
                      undefined,
                  })
              }
            >
              <MenuItem value="">
                {
                  frameworkAvailable
                    ? 'All frameworks'
                    : 'Mapping unavailable'
                }
              </MenuItem>

              {props.options.frameworks.map(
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
          </Tooltip>

          <TextField
            select
            size="small"
            label="Collection Type"
            value={
              props.filters.collectionType ??
              ''
            }
            onChange={
              event =>
                props.onChange({
                  ...props.filters,
                  collectionType:
                    event.target.value ||
                    undefined,
                })
            }
          >
            <MenuItem value="">
              All collection types
            </MenuItem>

            {props.options.collectionTypes.map(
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
            select
            size="small"
            label="Assessments"
            value={
              props.filters.assessmentsUsing ??
              ''
            }
            onChange={
              event =>
                props.onChange({
                  ...props.filters,
                  assessmentsUsing:
                    event.target.value
                      ? event.target
                          .value as
                          ArtifactAssessmentUsageFilter
                      : undefined,
                })
            }
          >
            <MenuItem value="">
              Any usage
            </MenuItem>

            <MenuItem value="used">
              Used in assessments
            </MenuItem>

            <MenuItem value="unused">
              Not used
            </MenuItem>
          </TextField>

          <TextField
            select
            size="small"
            label="Last Updated"
            value={
              props.filters.updatedRange ??
              ''
            }
            onChange={
              event =>
                props.onChange({
                  ...props.filters,
                  updatedRange:
                    event.target.value
                      ? event.target
                          .value as
                          ArtifactUpdatedRange
                      : undefined,
                })
            }
          >
            <MenuItem value="">
              Any time
            </MenuItem>

            <MenuItem value="7d">
              Last 7 days
            </MenuItem>

            <MenuItem value="30d">
              Last 30 days
            </MenuItem>

            <MenuItem value="90d">
              Last 90 days
            </MenuItem>
          </TextField>

          {applicabilityDefinitions.map(
            definition => {
              const selected =
                selectedApplicabilityValues(
                  props.filters,
                  definition.stableKey,
                )

              if (
                definition.selectionMode ===
                'Multiple'
              ) {
                return (
                  <FormControl
                    key={
                      definition.id
                    }
                    size="small"
                    fullWidth
                  >
                    <InputLabel
                      id={
                        `artifact-applicability-${definition.id}`
                      }
                    >
                      {definition.name}
                    </InputLabel>

                    <Select<string[]>
                      labelId={
                        `artifact-applicability-${definition.id}`
                      }
                      multiple
                      label={
                        definition.name
                      }
                      value={
                        selected
                      }
                      onChange={
                        event =>
                          handleMultipleApplicabilityChange(
                            definition.stableKey,
                            event,
                          )
                      }
                      renderValue={
                        values =>
                          values.length ===
                          0
                            ? 'All'
                            : definition.values
                                .filter(
                                  value =>
                                    values.includes(
                                      value.stableKey,
                                    ),
                                )
                                .map(
                                  value =>
                                    value.name,
                                )
                                .join(', ')
                      }
                    >
                      {definition.values.map(
                        value => (
                          <MenuItem
                            key={
                              value.id
                            }
                            value={
                              value.stableKey
                            }
                          >
                            <Checkbox
                              checked={
                                selected.includes(
                                  value.stableKey,
                                )
                              }
                            />

                            <ListItemText
                              primary={
                                value.name
                              }
                            />
                          </MenuItem>
                        ),
                      )}
                    </Select>
                  </FormControl>
                )
              }

              return (
                <TextField
                  key={
                    definition.id
                  }
                  select
                  size="small"
                  label={
                    definition.name
                  }
                  value={
                    selected[0] ??
                    ''
                  }
                  onChange={
                    event =>
                      updateApplicability(
                        definition.stableKey,
                        event.target.value
                          ? [
                              event.target
                                .value,
                            ]
                          : [],
                      )
                  }
                >
                  <MenuItem value="">
                    All {definition.name}
                  </MenuItem>

                  {definition.values.map(
                    value => (
                      <MenuItem
                        key={
                          value.id
                        }
                        value={
                          value.stableKey
                        }
                      >
                        {value.name}
                      </MenuItem>
                    ),
                  )}
                </TextField>
              )
            },
          )}
        </Box>

        <Stack
          direction="row"
          spacing={0.75}
          sx={{
            alignItems:
              'center',
            flexShrink:
              0,
          }}
        >
          <Button
            size="small"
            variant="text"
            onClick={
              props.onClear
            }
            sx={{
              whiteSpace:
                'nowrap',
            }}
          >
            Clear All
          </Button>

          <Tooltip title="Close filters">
            <IconButton
              size="small"
              onClick={
                props.onClose
              }
              aria-label="Close filters"
            >
              <CloseRoundedIcon
                fontSize="small"
              />
            </IconButton>
          </Tooltip>
        </Stack>
      </Stack>
    </Paper>
  )
}
