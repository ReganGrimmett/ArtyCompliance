import {
  Card,
  CardContent,
  Chip,
  Stack,
  Typography,
} from "@mui/material"


const items = [
  {
    label: "Scope confirmed",
    complete: true,
  },
  {
    label: "Assessment team assigned",
    complete: true,
  },
  {
    label: "Service agreements validated",
    complete: true,
  },
  {
    label: "Evidence collection complete",
    complete: false,
  },
]


export default function AssessmentPreparationReadinessPanel() {

  const ready =
    items.every(item => item.complete)


  return (
    <Card
      variant="outlined"
    >

      <CardContent>

        <Stack spacing={2}>

          <Typography
            variant="subtitle1"
            sx={{
              fontWeight: 700,
            }}
          >
            Preparation Readiness
          </Typography>


          {
            items.map(item => (
              <Stack
                key={item.label}
                direction="row"
                sx={{
                  justifyContent: "space-between",
                }}
              >

                <Typography
                  variant="body2"
                >
                  {item.label}
                </Typography>


                <Chip
                  size="small"
                  label={
                    item.complete
                      ? "Complete"
                      : "Incomplete"
                  }
                />

              </Stack>
            ))
          }


          <Chip
            label={
              ready
                ? "Ready"
                : "Not Ready"
            }
          />

        </Stack>

      </CardContent>

    </Card>
  )
}
