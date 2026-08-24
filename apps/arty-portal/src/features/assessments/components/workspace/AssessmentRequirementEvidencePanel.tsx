import {
  Button,
  Card,
  CardContent,
  Divider,
  Stack,
  Typography,
} from "@mui/material"

import type {
  AssessmentExecutionNode,
} from "../../../../services/api/assessmentExecution"


interface Props {
  node: AssessmentExecutionNode
}


export default function AssessmentRequirementEvidencePanel({
  node,
}: Props) {

  const required =
    node.evidenceRequirementCount

  const collected =
    node.collectedEvidenceCount

  const percentage =
    required === 0
      ? 100
      : Math.round(
          (collected / required) * 100,
        )


  return (
    <Stack spacing={2}>

      <Typography
        variant="subtitle1"
        sx={{
          fontWeight: 700,
        }}
      >
        Evidence Readiness
      </Typography>


      <Card variant="outlined">
        <CardContent>

          <Typography>
            {percentage}% Complete
          </Typography>

          <Typography
            variant="body2"
            color="text.secondary"
          >
            Required: {required}
            {" | "}
            Collected: {collected}
            {" | "}
            Missing: {Math.max(required - collected, 0)}
          </Typography>

        </CardContent>
      </Card>


      <Typography
        variant="subtitle1"
        sx={{
          fontWeight: 700,
        }}
      >
        Linked Artifacts
      </Typography>


      <Card variant="outlined">
        <CardContent>

          <Typography
            sx={{
              fontWeight: 700,
            }}
          >
            No linked artifacts
          </Typography>


          <Typography
            variant="body2"
            color="text.secondary"
          >
            Artifact relationships, provenance, and validation history will appear here.
          </Typography>


          <Divider
            sx={{
              my: 2,
            }}
          />


          <Stack
            direction="row"
            spacing={1}
          >

            <Button
              variant="outlined"
            >
              Link Artifact
            </Button>


            <Button
              variant="outlined"
            >
              Request Evidence
            </Button>


            <Button
              variant="outlined"
            >
              Upload Evidence
            </Button>

          </Stack>


        </CardContent>
      </Card>


    </Stack>
  )
}
