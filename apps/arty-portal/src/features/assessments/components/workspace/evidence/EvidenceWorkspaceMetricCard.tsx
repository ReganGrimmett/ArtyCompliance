import {
  Card,
  CardContent,
  Typography,
} from '@mui/material'

export interface EvidenceWorkspaceMetricCardProps {
  readonly title: string
  readonly value: string | number
  readonly description?: string
}

export function EvidenceWorkspaceMetricCard(
  props: EvidenceWorkspaceMetricCardProps,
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
          {props.title}
        </Typography>

        <Typography
          variant="h4"
        >
          {props.value}
        </Typography>

        {
          props.description && (
            <Typography
              variant="body2"
              color="text.secondary"
            >
              {props.description}
            </Typography>
          )
        }
      </CardContent>
    </Card>
  )
}