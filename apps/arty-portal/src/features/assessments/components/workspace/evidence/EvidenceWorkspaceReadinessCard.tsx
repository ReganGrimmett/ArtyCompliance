import {
  Card,
  CardContent,
  Typography,
} from '@mui/material'

export interface EvidenceWorkspaceReadinessCardProps {
  readonly artifactCount: number
  readonly requestCount: number
  readonly readyCount: number
  readonly pendingCount: number
}

export function EvidenceWorkspaceReadinessCard(
  props: EvidenceWorkspaceReadinessCardProps,
) {
  return (
    <Card
      variant="outlined"
    >
      <CardContent>
        <Typography
          variant="h6"
          sx={{
            fontWeight: 700,
          }}
        >
          Evidence Readiness
        </Typography>

        <Typography variant="body2">
          Artifacts: {props.artifactCount}
        </Typography>

        <Typography variant="body2">
          Requests: {props.requestCount}
        </Typography>

        <Typography variant="body2">
          Ready: {props.readyCount}
        </Typography>

        <Typography variant="body2">
          Pending: {props.pendingCount}
        </Typography>
      </CardContent>
    </Card>
  )
}