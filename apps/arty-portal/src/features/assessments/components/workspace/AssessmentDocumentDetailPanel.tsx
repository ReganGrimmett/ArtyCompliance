import {
  Card,
  CardContent,
  Chip,
  Stack,
  Typography,
} from "@mui/material"

import AssessmentDocumentActions from "./AssessmentDocumentActions"

import AssessmentDocumentVersionTimeline from "./AssessmentDocumentVersionTimeline"

import AssessmentDocumentRelationships from "./AssessmentDocumentRelationships"


interface Props {
  name: string
  version: string
  status: string
  locked?: boolean
}


export default function AssessmentDocumentDetailPanel({
  name,
  version,
  status,
  locked = false,
}: Props) {

  return (
    <Card
      variant="outlined"
    >

      <CardContent>

        <Stack spacing={2}>

          <Typography
            variant="h6"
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
              label={`Version ${version}`}
            />

            <Chip
              label={status}
            />


            {
              locked &&
              (
                <Chip
                  color="warning"
                  label="Locked"
                />
              )
            }

          </Stack>


          <AssessmentDocumentActions />


          <AssessmentDocumentVersionTimeline />


          <AssessmentDocumentRelationships />


        </Stack>

      </CardContent>

    </Card>
  )
}
