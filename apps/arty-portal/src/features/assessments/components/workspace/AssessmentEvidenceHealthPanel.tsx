import {
  useEffect,
  useState,
} from "react"

import {
  Card,
  CardContent,
  CircularProgress,
  Stack,
  Typography,
} from "@mui/material"

import {
  getAssessmentEvidenceQaPolicy,
  listEvidenceReuses,
} from "../../../../services/api/evidence"


interface Props {
  organizationId: string
  assessmentId: string
}


export default function AssessmentEvidenceHealthPanel({
  organizationId,
  assessmentId,
}: Props) {

  const [
    qaPolicy,
    setQaPolicy,
  ] = useState<Record<string, unknown> | null>(null)


  const [
    reuseCount,
    setReuseCount,
  ] = useState(0)


  const [
    loading,
    setLoading,
  ] = useState(true)


  useEffect(() => {

    let active = true


    Promise.all([
      getAssessmentEvidenceQaPolicy(
        organizationId,
        assessmentId,
      ),
      listEvidenceReuses(
        organizationId,
        assessmentId,
      ),
    ])
      .then(
        ([
          policyResult,
          reuseResult,
        ]) => {

          if (!active) {
            return
          }

          setQaPolicy(
            policyResult,
          )

          setReuseCount(
            reuseResult.length,
          )

        },
      )
      .catch(() => {

        if (active) {
          setQaPolicy(null)
          setReuseCount(0)
        }

      })
      .finally(() => {

        if (active) {
          setLoading(false)
        }

      })


    return () => {
      active = false
    }

  }, [
    organizationId,
    assessmentId,
  ])


  if (loading) {
    return (
      <CircularProgress />
    )
  }


  return (
    <Card
      variant="outlined"
      sx={{
        mt: 2,
      }}
    >

      <CardContent>

        <Stack spacing={1}>

          <Typography
            variant="h6"
            sx={{
              fontWeight: 700,
            }}
          >
            Evidence Health
          </Typography>


          <Typography>
            QA Approval Required:
            {
              qaPolicy?.requireQaApproval
                ? " Yes"
                : " No"
            }
          </Typography>


          <Typography>
            Evidence Reuse Relationships:
            {" "}
            {reuseCount}
          </Typography>


          <Typography
            color="text.secondary"
          >
            Evidence governance controls are connected to the assessment scope.
          </Typography>

        </Stack>

      </CardContent>

    </Card>
  )
}
