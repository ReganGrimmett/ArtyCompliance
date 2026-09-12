import {
  useEffect,
  useState,
} from 'react'

import {
  Alert,
  Box,
  Card,
  CardContent,
  CircularProgress,
  Stack,
  Typography,
} from '@mui/material'

import {
  getFrameworkDrilldownRelationships,
  type FrameworkDrilldownRelationshipSummary,
} from '../../../../../services/api/frameworks'

type Props = {
  organizationId: string
  frameworkId: string
  versionId: string
  logicalNodeId: string | null
  nodeLabel: string | null
}

function RelationshipMetric(
  props: {
    label: string
    value: number
    description: string
  },
) {
  return (
    <Card variant="outlined">
      <CardContent>
        <Typography
          variant="overline"
          color="text.secondary"
        >
          {props.label}
        </Typography>

        <Typography
          variant="h4"
          sx={{
            fontWeight: 800,
          }}
        >
          {props.value}
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
        >
          {props.description}
        </Typography>
      </CardContent>
    </Card>
  )
}

export default function FrameworkDrilldownRelationshipPanel(
  props: Props,
) {
  const [
    result,
    setResult,
  ] =
    useState<
      FrameworkDrilldownRelationshipSummary |
      null
    >(null)

  const [
    loading,
    setLoading,
  ] =
    useState(true)

  const [
    error,
    setError,
  ] =
    useState<string | null>(
      null,
    )

  useEffect(
    () => {
      let cancelled =
        false

      const timer =
        window.setTimeout(
          () => {
            const load =
              async () => {
                setLoading(
                  true,
                )
                setError(
                  null,
                )

                try {
                  const next =
                    await getFrameworkDrilldownRelationships(
                      props.organizationId,
                      props.frameworkId,
                      props.versionId,
                      props.logicalNodeId,
                    )

                  if (!cancelled) {
                    setResult(
                      next,
                    )
                  }
                }
                catch (caught) {
                  if (!cancelled) {
                    setError(
                      caught instanceof
                        Error
                        ? caught.message
                        : 'Unable to load Framework relationships.',
                    )
                  }
                }
                finally {
                  if (!cancelled) {
                    setLoading(
                      false,
                    )
                  }
                }
              }

            void load()
          },
          0,
        )

      return () => {
        cancelled =
          true

        window.clearTimeout(
          timer,
        )
      }
    },
    [
      props.frameworkId,
      props.logicalNodeId,
      props.organizationId,
      props.versionId,
    ],
  )

  if (loading) {
    return (
      <Box
        sx={{
          minHeight:
            240,
          display:
            'grid',
          placeItems:
            'center',
        }}
      >
        <CircularProgress />
      </Box>
    )
  }

  if (error) {
    return (
      <Alert severity="error">
        {error}
      </Alert>
    )
  }

  if (!result) {
    return null
  }

  return (
    <Stack spacing={2}>
      <Box>
        <Typography
          variant="h6"
          sx={{
            fontWeight: 800,
          }}
        >
          Relationships
        </Typography>

        <Typography
          variant="body2"
          color="text.secondary"
          sx={{
            mt:
              0.5,
          }}
        >
          {result.isNodeScoped
            ? `Derived relationships for ${props.nodeLabel ?? 'the selected Framework node'}.`
            : 'Derived relationships for the exact selected Framework Version.'}
        </Typography>
      </Box>

      <Box
        sx={{
          display:
            'grid',
          gridTemplateColumns: {
            xs:
              '1fr',
            sm:
              'repeat(2,minmax(0,1fr))',
            xl:
              'repeat(4,minmax(0,1fr))',
          },
          gap:
            1.5,
        }}
      >
        <RelationshipMetric
          label="Assessments"
          value={
            result.assessmentCount
          }
          description="Assessments pinned to this exact version/context"
        />

        <RelationshipMetric
          label="Assessment Nodes"
          value={
            result.assessmentNodeCount
          }
          description="Materialized Assessment node snapshots"
        />

        <RelationshipMetric
          label="Artifact Definitions"
          value={
            result.artifactDefinitionMappingCount
          }
          description="Governed Artifact Definition mappings"
        />

        <RelationshipMetric
          label="Organization Artifacts"
          value={
            result.organizationArtifactMappingCount
          }
          description="Canonical Organization Artifact mappings"
        />

        <RelationshipMetric
          label="Evidence Bindings"
          value={
            result.evidenceBindingCount
          }
          description="Assessment evidence bindings"
        />

        <RelationshipMetric
          label="Source Links"
          value={
            result.sourceDocumentLinkCount
          }
          description="Version-specific source-document links"
        />

        <RelationshipMetric
          label="Semantic Bridges"
          value={
            result.versionSemanticBridgeCount
          }
          description="Validated cross-version semantic bridges"
        />
      </Box>

      <Alert
        severity="info"
        variant="outlined"
      >
        Relationship counts are derived from canonical records. Historical Framework Version references are not rewritten.
      </Alert>
    </Stack>
  )
}