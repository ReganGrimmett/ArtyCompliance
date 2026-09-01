import {
  Card,
  CardContent,
  Typography,
} from '@mui/material'

export interface EvidenceWorkspaceSummaryCardProps {
  readonly title: string
  readonly values: ReadonlyArray<{
    readonly label: string
    readonly value: string | number
  }>
}

export function EvidenceWorkspaceSummaryCard(
  props: EvidenceWorkspaceSummaryCardProps,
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

        {
          props.values.map(
            value => (
              <Typography
                key={value.label}
                variant="body2"
              >
                {value.label}
                {': '}
                {value.value}
              </Typography>
            ),
          )
        }
      </CardContent>
    </Card>
  )
}