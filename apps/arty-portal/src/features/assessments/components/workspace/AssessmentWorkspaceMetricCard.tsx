import {
  Card,
  CardContent,
  Typography,
} from "@mui/material"

interface Props {
  label: string
  value: string | number
  description?: string
}

export default function AssessmentWorkspaceMetricCard({
  label,
  value,
  description,
}: Props) {

  return (
    <Card
      variant="outlined"
    >
      <CardContent>

        <Typography
          variant="overline"
          color="text.secondary"
        >
          {label}
        </Typography>

        <Typography
          variant="h4"
          sx={{
            fontWeight: 700,
          }}
        >
          {value}
        </Typography>

        {
          description
          ? (
            <Typography
              variant="body2"
              color="text.secondary"
            >
              {description}
            </Typography>
          )
          : null
        }

      </CardContent>
    </Card>
  )
}
