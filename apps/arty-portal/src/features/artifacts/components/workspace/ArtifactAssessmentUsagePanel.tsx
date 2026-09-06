import {
  Alert,
  Card,
  CardContent,
  Stack,
  Typography,
} from '@mui/material'

type Props = {
  artifactId?: string
}

export default function ArtifactAssessmentUsagePanel(
  props: Props,
) {
  const hasArtifactContext =
    Boolean(
      props.artifactId,
    )

  return (
    <Card variant="outlined">
      <CardContent>
        <Stack spacing={1.5}>
          <Typography
            sx={{
              fontWeight:
                700,
            }}
          >
            Assessment Usage
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
          >
            Assessment usage is derived from canonical Organization Artifact relationships rather than Artifact Definition preview data.
          </Typography>

          <Alert
            severity="info"
            variant="outlined"
          >
            {hasArtifactContext
              ? 'Open the corresponding Organization Artifact to review the Assessments currently using it.'
              : 'Open an Organization Artifact to review its current Assessment usage.'}
          </Alert>
        </Stack>
      </CardContent>
    </Card>
  )
}
