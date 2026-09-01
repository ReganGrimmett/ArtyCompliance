import {
  Card,
  CardContent,
  Typography,
} from '@mui/material'

export interface EvidenceWorkspaceIntegrityCardProps {
  readonly artifactIntegrity: string
  readonly navigationModel: string
  readonly tenantBoundary: string
}

export function EvidenceWorkspaceIntegrityCard(
  props: EvidenceWorkspaceIntegrityCardProps,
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
          Workspace Integrity
        </Typography>

        <Typography variant="body2">
          Artifact Integrity: {props.artifactIntegrity}
        </Typography>

        <Typography variant="body2">
          Navigation Model: {props.navigationModel}
        </Typography>

        <Typography variant="body2">
          Tenant Boundary: {props.tenantBoundary}
        </Typography>
      </CardContent>
    </Card>
  )
}