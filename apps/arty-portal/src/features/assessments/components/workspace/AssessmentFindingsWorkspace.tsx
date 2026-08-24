import {
  useEffect,
  useState,
} from "react"

import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"

import {
  listAssessmentFindings,
  type AssessmentFindingSummary,
} from "../../../../services/api/findings"

import {
  listAssessmentPoamPlans,
} from "../../../../services/api/poam"


interface Props {
  organizationId: string
  assessmentId: string
}


export default function AssessmentFindingsWorkspace({
  organizationId,
  assessmentId,
}: Props) {

  const [
    findings,
    setFindings,
  ] = useState<AssessmentFindingSummary[]>([])


  const [
    poamCount,
    setPoamCount,
  ] = useState(0)


  useEffect(() => {

    let active = true

    Promise.all([
      listAssessmentFindings(
        organizationId,
        assessmentId,
      ),
      listAssessmentPoamPlans(
        organizationId,
        assessmentId,
      ),
    ])
      .then(
        ([
          findingResult,
          poamResult,
        ]) => {

          if (!active) {
            return
          }

          setFindings(
            findingResult ?? [],
          )

          setPoamCount(
            poamResult?.length ?? 0,
          )

        },
      )
      .catch(() => {

        if (active) {
          setFindings([])
          setPoamCount(0)
        }

      })


    return () => {
      active = false
    }

  }, [
    organizationId,
    assessmentId,
  ])


  return (
    <Stack spacing={2}>

      <Typography
        variant="h6"
        sx={{
          fontWeight: 700,
        }}
      >
        Findings / POA&M
      </Typography>


      <Card variant="outlined">
        <CardContent>

          <Typography>
            Findings
          </Typography>

          <Typography color="text.secondary">
            {findings.length} findings linked to this assessment
          </Typography>

        </CardContent>
      </Card>


      <Card variant="outlined">
        <CardContent>

          <Typography>
            POA&M Plans
          </Typography>

          <Typography color="text.secondary">
            {poamCount} plans available
          </Typography>

        </CardContent>
      </Card>

    </Stack>
  )
}