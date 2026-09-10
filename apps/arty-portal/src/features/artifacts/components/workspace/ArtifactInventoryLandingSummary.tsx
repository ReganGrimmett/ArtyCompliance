import FilterAltOutlinedIcon from '@mui/icons-material/FilterAltOutlined'
import Inventory2OutlinedIcon from '@mui/icons-material/Inventory2Outlined'
import ViewModuleOutlinedIcon from '@mui/icons-material/ViewModuleOutlined'

import {
  Box,
  Chip,
  Paper,
  Stack,
  Typography,
} from '@mui/material'

import type {
  ArtifactCardSize,
  ArtifactViewMode,
} from './ArtifactInventoryToolbar'

type Props = {
  totalCount: number
  loadedCount: number
  page: number
  pageSize: number
  viewMode: ArtifactViewMode
  cardSize: ArtifactCardSize
  filterCount: number
  searchActive: boolean
}

type MetricProps = {
  label: string
  value: string | number
  description: string
}

function Metric(
  props: MetricProps,
) {
  return (
    <Box
      sx={{
        minWidth: 0,
        px: {
          xs: 1.75,
          md: 2,
        },
        py: 1.6,
        border: 1,
        borderColor:
          'divider',
        borderRadius: 2,
        bgcolor:
          'background.default',
      }}
    >
      <Typography
        variant="caption"
        color="text.secondary"
        sx={{
          display:
            'block',
          fontWeight:
            750,
          letterSpacing:
            '0.025em',
          textTransform:
            'uppercase',
        }}
      >
        {props.label}
      </Typography>

      <Typography
        variant="h6"
        sx={{
          mt: 0.35,
          fontWeight:
            850,
          lineHeight:
            1.2,
          overflow:
            'hidden',
          textOverflow:
            'ellipsis',
          whiteSpace:
            'nowrap',
        }}
        title={
          String(
            props.value,
          )
        }
      >
        {props.value}
      </Typography>

      <Typography
        variant="caption"
        color="text.secondary"
        sx={{
          display:
            'block',
          mt: 0.35,
          lineHeight:
            1.4,
        }}
      >
        {props.description}
      </Typography>
    </Box>
  )
}

function capitalize(
  value: string,
) {
  if (!value) {
    return value
  }

  return (
    value.charAt(0)
      .toUpperCase() +
    value.slice(1)
  )
}

export default function ArtifactInventoryLandingSummary(
  props: Props,
) {
  const hasResult =
    props.loadedCount >
    0

  const firstVisible =
    hasResult
      ? (
          props.page *
            props.pageSize
        ) + 1
      : 0

  const lastVisible =
    hasResult
      ? Math.min(
          firstVisible +
            props.loadedCount -
            1,
          props.totalCount,
        )
      : 0

  const resultLabel =
    props.searchActive ||
    props.filterCount >
      0
      ? 'Matching Artifacts'
      : 'Total Artifacts'

  const resultDescription =
    props.searchActive ||
    props.filterCount >
      0
      ? 'Authoritative server result after the current query'
      : 'Organization Artifacts in the current library scope'

  const pageValue =
    hasResult
      ? `${firstVisible}-${lastVisible}`
      : '0'

  const presentation =
    props.viewMode ===
      'table'
      ? 'List view'
      : `${capitalize(
          props.cardSize,
        )} cards`

  const queryState =
    [
      props.searchActive
        ? 'Search active'
        : null,

      props.filterCount >
      0
        ? `${props.filterCount} filter${
            props.filterCount ===
            1
              ? ''
              : 's'
          }`
        : null,
    ]
      .filter(Boolean)
      .join(' / ') ||
    'No filters applied'

  return (
    <Paper
      variant="outlined"
      data-testid="artifact-enterprise-library-summary"
      sx={{
        p: {
          xs: 2,
          md: 2.5,
        },
        borderRadius: 3,
        overflow:
          'hidden',
      }}
    >
      <Stack
        direction={{
          xs:
            'column',
          md:
            'row',
        }}
        spacing={2}
        sx={{
          alignItems: {
            xs:
              'stretch',
            md:
              'flex-start',
          },
          justifyContent:
            'space-between',
        }}
      >
        <Stack
          direction="row"
          spacing={1.5}
          sx={{
            minWidth:
              0,
            alignItems:
              'flex-start',
          }}
        >
          <Box
            sx={{
              width:
                46,
              height:
                46,
              borderRadius:
                2.25,
              display:
                'grid',
              placeItems:
                'center',
              bgcolor:
                'action.hover',
              color:
                'primary.main',
              flexShrink:
                0,
            }}
          >
            <Inventory2OutlinedIcon />
          </Box>

          <Box
            sx={{
              minWidth:
                0,
            }}
          >
            <Typography
              variant="h5"
              sx={{
                fontWeight:
                  850,
                lineHeight:
                  1.2,
              }}
            >
              Organization Artifact Library
            </Typography>

            <Typography
              variant="body2"
              color="text.secondary"
              sx={{
                mt:
                  0.65,
                maxWidth:
                  920,
                lineHeight:
                  1.6,
              }}
            >
              One canonical inventory of Organization-owned Artifacts. Search, filtering, sorting, lifecycle scope, and pagination remain server-backed.
            </Typography>
          </Box>
        </Stack>

        <Stack
          direction="row"
          spacing={0.75}
          useFlexGap
          sx={{
            flexWrap:
              'wrap',
            justifyContent: {
              md:
                'flex-end',
            },
          }}
        >
          <Chip
            size="small"
            variant="outlined"
            icon={
              <Inventory2OutlinedIcon />
            }
            label="Canonical Organization Artifacts"
          />

          <Chip
            size="small"
            variant="outlined"
            icon={
              <FilterAltOutlinedIcon />
            }
            label={
              queryState
            }
          />

          <Chip
            size="small"
            variant="outlined"
            icon={
              <ViewModuleOutlinedIcon />
            }
            label={
              presentation
            }
          />
        </Stack>
      </Stack>

      <Box
        sx={{
          display:
            'grid',
          gridTemplateColumns: {
            xs:
              'repeat(2,minmax(0,1fr))',
            lg:
              'repeat(4,minmax(0,1fr))',
          },
          gap:
            1.25,
          mt:
            2.25,
        }}
      >
        <Metric
          label={
            resultLabel
          }
          value={
            props.totalCount
          }
          description={
            resultDescription
          }
        />

        <Metric
          label="Current Page"
          value={
            pageValue
          }
          description={
            props.totalCount >
            0
              ? `of ${props.totalCount} result${
                  props.totalCount ===
                  1
                    ? ''
                    : 's'
                }`
              : 'No Artifact rows are currently returned'
          }
        />

        <Metric
          label="Presentation"
          value={
            presentation
          }
          description="User presentation preference only"
        />

        <Metric
          label="Query State"
          value={
            props.searchActive ||
            props.filterCount >
              0
              ? 'Filtered'
              : 'All'
          }
          description={
            queryState
          }
        />
      </Box>
    </Paper>
  )
}
