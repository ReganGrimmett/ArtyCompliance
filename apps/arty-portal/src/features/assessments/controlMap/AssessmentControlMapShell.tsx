import { halfBubbleViewportPaper } from './assessmentControlMapHalfBubbleViewport'
import type {
  ReactNode,
} from 'react'

import {
  Badge,
  Box,
  Button,
  ButtonBase,
  Chip,
  Dialog,
  DialogContent,
  Divider,
  IconButton,
  Paper,
  Stack,
  TextField,
  ToggleButton,
  ToggleButtonGroup,
  Tooltip,
  Typography,
  useMediaQuery,
} from '@mui/material'

import AddRoundedIcon
  from '@mui/icons-material/AddRounded'

import CenterFocusStrongRoundedIcon
  from '@mui/icons-material/CenterFocusStrongRounded'

import CloseRoundedIcon
  from '@mui/icons-material/CloseRounded'

import FilterListRoundedIcon
  from '@mui/icons-material/FilterListRounded'

import HubRoundedIcon
  from '@mui/icons-material/HubRounded'

import RemoveRoundedIcon
  from '@mui/icons-material/RemoveRounded'

import RestartAltRoundedIcon
  from '@mui/icons-material/RestartAltRounded'

import type {
  AssessmentControlMapDisplayMode,
  AssessmentControlMapLevel,
  AssessmentControlMapPresentationState,
  AssessmentControlMapVisualization,
} from './assessmentControlMapState'

import type {
  AssessmentControlMapProjection,
} from './assessmentControlMapModel'

type Props = {
  availableVisualizations?: readonly AssessmentControlMapVisualization[]
  evidenceAvailable?: boolean
  onFitToView?: () => void
  fitOverview?: boolean
  open: boolean
  projection:
    AssessmentControlMapProjection
  presentation:
    AssessmentControlMapPresentationState
  activeFilterCount: number
  children: ReactNode
  onClose: () => void
  onLevelChange:
    (
      level:
        AssessmentControlMapLevel,
    ) => void
  onVisualizationChange:
    (
      visualization:
        AssessmentControlMapVisualization,
    ) => void
  onDisplayModeChange:
    (
      mode:
        AssessmentControlMapDisplayMode,
    ) => void
  onSearchChange:
    (
      search:
        string,
    ) => void
  onOpenFilters:
    () => void
  onResetView:
    () => void
  onZoomChange:
    (
      zoomPercent:
        number,
    ) => void
  onOpenAssessmentObjectives:
    () => void
}

function frameworkLabel(
  projection:
    AssessmentControlMapProjection,
) {
  return [
    projection.scope.frameworkName,
    projection.scope.frameworkLevel,
    projection.scope.frameworkRevision,
  ]
    .map(
      value =>
        value.trim(),
    )
    .filter(
      Boolean,
    )
    .join(
      ' · ',
    )
}

function trendingPercent(
  projection:
    AssessmentControlMapProjection,
) {
  if (
    projection.metrics.objectiveCount ===
    0
  ) {
    return 0
  }

  return Math.round(
    (
      projection.metrics
        .trendingMetCount /
      projection.metrics
        .objectiveCount
    ) *
      100,
  )
}

function currentLocationLabel(
  projection:
    AssessmentControlMapProjection,
) {
  const current =
    projection.currentLocation

  if (!current) {
    return 'Assessment overview'
  }

  const family =
    projection.families.find(
      item =>
        item.assessmentFrameworkNodeId ===
        current.familyAssessmentNodeId,
    )

  const control =
    projection.controls.find(
      item =>
        item.assessmentFrameworkNodeId ===
        current.controlAssessmentNodeId,
    )

  const objective =
    projection.objectives.find(
      item =>
        item.assessmentFrameworkNodeId ===
        current.objectiveAssessmentNodeId,
    )

  return [
    family?.title,
    control?.shortCode,
    objective?.shortCode,
  ]
    .filter(
      Boolean,
    )
    .join(
      ' / ',
    ) ||
    'Assessment overview'
}

function MetricSelector({
  label,
  value,
  active,
  onClick,
}: {
  label: string
  value:
    | string
    | number
  active?: boolean
  onClick?: () => void
}) {
  const content = (
    <Paper
      variant="outlined"
      sx={{
        minWidth:
          112,
        px:
          1.5,
        py:
          1.15,
        borderRadius:
          2,
        borderColor:
          active
            ? 'primary.main'
            : 'divider',
        boxShadow:
          active
            ? theme =>
                `0 0 0 1px ${theme.palette.primary.main}`
            : 'none',
        bgcolor:
          active
            ? 'action.selected'
            : 'background.paper',
      }}
    >
      <Typography
        variant="h6"
        sx={{
          lineHeight:
            1.1,
          fontWeight:
            750,
        }}
      >
        {value}
      </Typography>

      <Typography
        variant="caption"
        color="text.secondary"
        sx={{
          display:
            'block',
          mt:
            0.35,
          fontWeight:
            active
              ? 700
              : 600,
          whiteSpace:
            'nowrap',
        }}
      >
        {label}
      </Typography>
    </Paper>
  )

  if (!onClick) {
    return content
  }

  return (
    <ButtonBase
      onClick={
        onClick
      }
      sx={{
        borderRadius:
          2,
        textAlign:
          'left',
      }}
    >
      {content}
    </ButtonBase>
  )
}

export default function AssessmentControlMapShell({
  availableVisualizations = ['orbital', 'half-bubble', 'swimlane'],
  evidenceAvailable = true,
  onFitToView,
  fitOverview = false,
  open,
  projection,
  presentation,
  activeFilterCount,
  children,
  onClose,
  onLevelChange,
  onVisualizationChange,
  onDisplayModeChange,
  onSearchChange,
  onOpenFilters,
  onResetView,
  onZoomChange,
  onOpenAssessmentObjectives,
}: Props) {
  const compactDialog =
    useMediaQuery(
      '(max-width:599px)',
    )

  const smallViewport = useMediaQuery('(max-width:599px)')
  const fittedWorkspace = (presentation.visualization === 'half-bubble' || presentation.visualization === 'swimlane') && !smallViewport

  const reducedMotion =
    useMediaQuery(
      '(prefers-reduced-motion: reduce)',
    )

  const selectedFramework =
    frameworkLabel(
      projection,
    )

  const currentLocation =
    currentLocationLabel(
      projection,
    )

  const trending =
    trendingPercent(
      projection,
    )

  const zoomOut =
    () =>
      onZoomChange(
        Math.max(
          60,
          presentation.zoomPercent -
            10,
        ),
      )

  const zoomIn =
    () =>
      onZoomChange(
        Math.min(
          160,
          presentation.zoomPercent +
            10,
        ),
      )

  return (
    <Dialog
      open={
        open
      }
      onClose={
        onClose
      }
      fullScreen={
        compactDialog
      }
      maxWidth={
        false
      }
      aria-labelledby="assessment-control-map-title"
      slotProps={{
        paper: {
          sx: {
            width:
              compactDialog
                ? '100%'
                : 'min(92vw,1760px)',
            height:
              compactDialog
                ? '100%'
                : 'min(90vh,1100px)',
            maxWidth:
              'none',
            maxHeight:
              'none',
            m:
              compactDialog
                ? 0
                : 2,
            borderRadius:
              compactDialog
                ? 0
                : 3,
            overflow:
              'hidden',
            border:
              compactDialog
                ? 'none'
                : '1px solid',
            borderColor:
              'divider',
            ...(fittedWorkspace ? halfBubbleViewportPaper : {}),
          },
        },
        backdrop: {
          sx: {
            bgcolor:
              'rgba(15,23,42,0.58)',
            backdropFilter:
              'blur(1.5px)',
          },
        },
      }}
    >
      <Box
        sx={{
          display:
            'flex',
          flexDirection:
            'column',
          minHeight:
            0,
          height:
            '100%',
        }}
      >
        <Box
          component="header"
          data-map-header="true"
          sx={{
            px: {
              xs:
                1.5,
              md:
                2.5,
            },
            pt:
              2,
            pb:
              1.5,
            borderBottom:
              '1px solid',
            borderColor:
              'divider',
            bgcolor:
              'background.paper',
          }}
        >
          <Stack
            data-map-header-row="true"
            direction={{
              xs:
                'column',
              xl:
                'row',
            }}
            spacing={
              1.5
            }
            sx={{
              alignItems: {
                xs:
                  'stretch',
                xl:
                  'center',
              },
              justifyContent:
                'space-between',
            }}
          >
            <Stack
              direction="row"
              data-map-heading="true"
              spacing={
                1.25
              }
              sx={{
                alignItems:
                  'center',
                minWidth:
                  0,
              }}
            >
              <Box
                sx={{
                  width:
                    42,
                  height:
                    42,
                  borderRadius:
                    2,
                  display:
                    'grid',
                  placeItems:
                    'center',
                  bgcolor:
                    'action.selected',
                  flex:
                    '0 0 auto',
                }}
              >
                <HubRoundedIcon />
              </Box>

              <Box
                sx={{
                  minWidth:
                    0,
                }}
              >
                <Typography
                  id="assessment-control-map-title"
                  variant="h6"
                  sx={{
                    fontWeight:
                      750,
                    lineHeight:
                      1.2,
                  }}
                >
                  Control Map
                </Typography>

                <Typography data-map-subtitle="true"
                  variant="body2"
                  color="text.secondary"
                  sx={{
                    mt:
                      0.25,
                  }}
                >
                  Explore the complete hierarchy and navigate the current Assessment.
                </Typography>
              </Box>
            </Stack>

            <Stack data-map-identity="true"
              direction="row"
              spacing={
                1
              }
              sx={{
                alignItems:
                  'center',
                flexWrap:
                  'wrap',
                gap:
                  1,
              }}
            >
              <Chip
                size="small"
                variant="outlined"
                label={
                  selectedFramework
                }
                title="Framework version pinned to this Assessment"
              />

              <Chip
                size="small"
                variant="outlined"
                label={
                  `Current: ${currentLocation}`
                }
              />

              <Tooltip title="Close Control Map">
                <IconButton
                  onClick={
                    onClose
                  }
                  aria-label="Close Control Map"
                >
                  <CloseRoundedIcon />
                </IconButton>
              </Tooltip>
            </Stack>
          </Stack>

          <Box data-map-metrics="true"
            sx={{
              mt:
                1.75,
              display:
                'flex',
              gap:
                1,
              overflowX:
                'auto',
              pb:
                0.5,
            }}
          >
            <MetricSelector
              label="Families"
              value={
                projection.metrics.familyCount
              }
              active={
                presentation.level ===
                'families'
              }
              onClick={() =>
                onLevelChange(
                  'families',
                )
              }
            />

            <MetricSelector
              label="Controls"
              value={
                projection.metrics.controlCount
              }
              active={
                presentation.level ===
                'controls'
              }
              onClick={() =>
                onLevelChange(
                  'controls',
                )
              }
            />

            <MetricSelector
              label="Sub Objectives"
              value={
                projection.metrics.objectiveCount
              }
              active={
                presentation.level ===
                'objectives'
              }
              onClick={() =>
                onLevelChange(
                  'objectives',
                )
              }
            />

            <MetricSelector
              label="Complete"
              value={
                `${Math.round(
                  projection.metrics
                    .completionPercent,
                )}%`
              }
            />

            <MetricSelector
              label="Trending Met"
              value={
                `${trending}%`
              }
            />
          </Box>
        </Box>

        <Box data-map-toolbar="true"
          sx={{
            px: {
              xs:
                1.5,
              md:
                2.5,
            },
            py:
              1.25,
            borderBottom:
              '1px solid',
            borderColor:
              'divider',
            bgcolor:
              'background.default',
          }}
        >
          <Stack data-map-toolbar-row="true"
            direction={{
              xs:
                'column',
              lg:
                'row',
            }}
            spacing={
              1
            }
            sx={{
              alignItems: {
                xs:
                  'stretch',
                lg:
                  'center',
              },
            }}
          >
            <TextField
              size="small"
              value={
                presentation.search
              }
              onChange={
                event =>
                  onSearchChange(
                    event.target.value,
                  )
              }
              placeholder="Search families, controls, or objectives..."
              slotProps={{
                htmlInput: {
                  'aria-label':
                    'Search Control Map',
                },
              }}
              sx={{
                minWidth: {
                  xs:
                    '100%',
                  lg:
                    330,
                },
              }}
            />

            <Button
              variant="outlined"
              startIcon={
                <FilterListRoundedIcon />
              }
              onClick={
                onOpenFilters
              }
            >
              <Badge
                badgeContent={
                  activeFilterCount
                }
                color="primary"
                invisible={
                  activeFilterCount ===
                  0
                }
                sx={{
                  '& .MuiBadge-badge': {
                    right:
                      -14,
                    top:
                      1,
                  },
                }}
              >
                Filters
              </Badge>
            </Button>

            <ToggleButtonGroup
              exclusive
              size="small"
              value={
                presentation.displayMode
              }
              onChange={
                (
                  _event,
                  value:
                    AssessmentControlMapDisplayMode |
                    null,
                ) => {
                  if (value) {
                    onDisplayModeChange(
                      value,
                    )
                  }
                }
              }
              aria-label="Control Map status visualization"
            >
              <ToggleButton value="trending">
                Trending
              </ToggleButton>

              <ToggleButton value="evidence" disabled={!evidenceAvailable}>
                Evidence
              </ToggleButton>

              <ToggleButton value="both" disabled={!evidenceAvailable}>
                Both
              </ToggleButton>
            </ToggleButtonGroup>

            <Box
              sx={{
                flex:
                  1,
              }}
            />

            <ToggleButtonGroup
              exclusive
              size="small"
              value={
                presentation.visualization
              }
              onChange={
                (
                  _event,
                  value:
                    AssessmentControlMapVisualization |
                    null,
                ) => {
                  if (value) {
                    onVisualizationChange(
                      value,
                    )
                  }
                }
              }
              aria-label="Control Map visualization"
            >
              <ToggleButton value="orbital" disabled={!availableVisualizations.includes('orbital')}>
                Orbital
              </ToggleButton>

              <ToggleButton value="half-bubble" disabled={!availableVisualizations.includes('half-bubble')}>
                Half Bubble
              </ToggleButton>

              <ToggleButton value="swimlane" disabled={!availableVisualizations.includes('swimlane')}>
                Swimlane
              </ToggleButton>
            </ToggleButtonGroup>
          </Stack>
        </Box>

        <DialogContent
          dividers={
            false
          }
          sx={{
            p:
              0,
            display:
              'flex',
            flexDirection:
              'column',
            minHeight:
              0,
            overflow:
              'hidden',
            bgcolor:
              'background.default',
          }}
        >
          <Box
            data-testid="assessment-control-map-visualization-host"
            sx={{
              flex:
                1,
              minHeight:
                0,
              overflow:
                'auto',
              transition:
                reducedMotion
                  ? 'none'
                  : 'opacity 220ms ease',
            }}
          >
            {children}
          </Box>
        </DialogContent>

        <Divider />

        <Box
          component="footer"
          data-map-footer="true"
          sx={{
            px: {
              xs:
                1.5,
              md:
                2.5,
            },
            py:
              1,
            bgcolor:
              'background.paper',
          }}
        >
          <Stack
            direction={{
              xs:
                'column',
              sm:
                'row',
            }}
            spacing={
              1
            }
            sx={{
              alignItems: {
                xs:
                  'stretch',
                sm:
                  'center',
              },
              justifyContent:
                'space-between',
            }}
          >
            <Stack data-map-footer-statuses="true"
              direction="row"
              spacing={
                1
              }
              sx={{
                alignItems:
                  'center',
                flexWrap:
                  'wrap',
                gap:
                  0.75,
              }}
            >
              <Chip
                size="small"
                variant="outlined"
                label={`Needs Evidence ${projection.metrics.needsEvidenceCount}`}
              />

              <Chip
                size="small"
                variant="outlined"
                label={`Trending Met ${projection.metrics.trendingMetCount}`}
              />

              <Chip
                size="small"
                variant="outlined"
                label={`Trending Not Met ${projection.metrics.trendingNotMetCount}`}
              />

              <Chip
                size="small"
                variant="outlined"
                label={`In Progress ${projection.metrics.inProgressCount}`}
              />

              <Chip
                size="small"
                variant="outlined"
                label={`Not Started ${projection.metrics.notStartedCount}`}
              />
            </Stack>

            <Stack data-map-footer-actions="true"
              direction="row"
              spacing={
                0.5
              }
              sx={{
                alignItems:
                  'center',
                justifyContent: {
                  xs:
                    'space-between',
                  sm:
                    'flex-end',
                },
              }}
            >
              <Button
                size="small"
                onClick={
                  onOpenAssessmentObjectives
                }
              >
                View Assessment Objectives
              </Button>

              <Button
                size="small"
                startIcon={
                  <RestartAltRoundedIcon />
                }
                onClick={
                  onResetView
                }
              >
                Reset View
              </Button>

              <Tooltip title="Zoom out">
                <IconButton
                  size="small"
                  onClick={
                    zoomOut
                  }
                  disabled={
                    presentation.zoomPercent <=
                    60
                  }
                  aria-label="Zoom Control Map out"
                >
                  <RemoveRoundedIcon />
                </IconButton>
              </Tooltip>

              <Typography
                variant="caption"
                sx={{
                  minWidth:
                    44,
                  textAlign:
                    'center',
                  fontWeight:
                    700,
                }}
              >
                {fitOverview ? 'Fit' : `${presentation.zoomPercent}%`}
              </Typography>

              <Tooltip title="Zoom in">
                <IconButton
                  size="small"
                  onClick={
                    zoomIn
                  }
                  disabled={
                    presentation.zoomPercent >=
                    160
                  }
                  aria-label="Zoom Control Map in"
                >
                  <AddRoundedIcon />
                </IconButton>
              </Tooltip>

              <Tooltip title="Fit to view">
                <IconButton
                  size="small"
                  onClick={() => {
                    onZoomChange(100)
                    onFitToView?.()
                  }}
                  aria-label="Fit Control Map to view"
                >
                  <CenterFocusStrongRoundedIcon />
                </IconButton>
              </Tooltip>
            </Stack>
          </Stack>
        </Box>
      </Box>
    </Dialog>
  )
}
