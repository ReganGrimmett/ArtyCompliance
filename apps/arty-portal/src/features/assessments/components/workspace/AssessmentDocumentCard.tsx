import {
  Card,
  CardContent,
  Chip,
  Stack,
  Typography,
} from "@mui/material"


interface Props {
  name: string
  version: string
  status: string
  updated: string
  locked?: boolean
}


export default function AssessmentDocumentCard({
  name,
  version,
  status,
  updated,
  locked = false,
}: Props) {

  return (
    <Card
      variant="outlined"
    >

      <CardContent>

        <Stack spacing={1}>

          <Typography
            variant="subtitle1"
            sx={{
              fontWeight: 700,
            }}
          >
            {name}
          </Typography>


          <Stack
            direction="row"
            spacing={1}
            sx={{
              flexWrap: "wrap",
            }}
          >

            <Chip
              size="small"
              label={`Version ${version}`}
            />

            <Chip
              size="small"
              label={status}
            />


            {
              locked &&
              (
                <Chip
                  size="small"
                  color="warning"
                  label="Locked"
                />
              )
            }

          </Stack>


          <Typography
            variant="body2"
            color="text.secondary"
          >
            Last updated: {updated}
          </Typography>


        </Stack>

      </CardContent>

    </Card>
  )
}
