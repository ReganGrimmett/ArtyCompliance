import type {
  ReactNode,
} from 'react'

import {
  Box,
  Paper,
  Typography,
} from '@mui/material'

import type {
  OrganizationArtifactLibrarySummary,
} from '../../../../services/api/organizationArtifacts'

import type {
  ArtifactCardSize,
  ArtifactViewMode,
} from './ArtifactInventoryToolbar'

type Props = {
  summary:
    OrganizationArtifactLibrarySummary

  /*
   * Retained as presentation/query inputs because the parent
   * workspace owns these values. They intentionally do not drive
   * operational widget counts.
   */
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
  value: ReactNode
  description: string
}

function Metric(
  props: MetricProps,
) {
  return (
    <Box
      sx={{
        minWidth:
          0,
      }}
    >
      <Typography
        variant="caption"
        color="text.secondary"
        sx={{
          display:
            'block',
          mb:
            0.45,
          fontWeight:
            700,
          letterSpacing:
            0.35,
          textTransform:
            'uppercase',
        }}
      >
        {props.label}
      </Typography>

      <Typography
        variant="h4"
        sx={{
          fontWeight:
            800,
          lineHeight:
            1.1,
        }}
      >
        {props.value}
      </Typography>

      <Typography
        variant="caption"
        color="text.secondary"
        sx={{
          display:
            'block',
          mt:
            0.5,
          lineHeight:
            1.4,
        }}
      >
        {props.description}
      </Typography>
    </Box>
  )
}

export default function ArtifactInventoryLandingSummary(
  props: Props,
) {
  return (
    <Paper
      variant="outlined"
      data-testid="artifact-enterprise-library-summary"
      aria-label="Organization Artifact operational summary"
      sx={{
        p: {
          xs:
            2,
          md:
            2.5,
        },
        borderRadius:
          3,
      }}
    >
      <Typography
        variant="h5"
        sx={{
          fontWeight:
            800,
        }}
      >
        Organization Artifact Library
      </Typography>

      <Typography
        variant="body2"
        color="text.secondary"
        sx={{
          mt:
            0.5,
          maxWidth:
            900,
        }}
      >
        Organization-wide operational counts are derived from the canonical Artifact Library and are independent of the current search, filters, page, or presentation mode.
      </Typography>

      <Box
        sx={{
          display:
            'grid',
          gridTemplateColumns: {
            xs:
              'repeat(2,minmax(0,1fr))',
            md:
              'repeat(4,minmax(0,1fr))',
          },
          gap:
            2,
          mt:
            2.5,
          pt:
            2.25,
          borderTop:
            1,
          borderColor:
            'divider',
        }}
      >
        <Metric
          label="Total Artifacts"
          value={
            props.summary
              .totalArtifacts
          }
          description="All Organization Artifacts except deleted recovery records."
        />

        <Metric
          label="Active Artifacts"
          value={
            props.summary
              .activeArtifacts
          }
          description="Non-deleted, non-archived Artifacts currently active in the Organization Library."
        />

        <Metric
          label="Draft Artifacts"
          value={
            props.summary
              .draftArtifacts
          }
          description="Active Artifacts with unpublished governed changes in the Draft publication state."
        />

        <Metric
          label="Change Requested"
          value={
            props.summary
              .changesRequested
          }
          description="Active Artifacts currently requiring requested changes before approval."
        />
      </Box>
    </Paper>
  )
}
