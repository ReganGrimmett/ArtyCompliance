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


export default function AssessmentEvidenceWorkspace({
  organizationId,
  assessmentId,
}: Props) {

  const [
    loading,
    setLoading,
  ] = useState(true)

  const [
    qaRequired,
    setQaRequired,
  ] = useState(false)

  const [
    reuseCount,
    setReuseCount,
  ] = useState(0)

  const [
    error,
    setError,
  ] = useState(false)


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
          policy,
          reuses,
        ]) => {

          if (!active) {
            return
          }

          setQaRequired(
            Boolean(
              policy?.requireQaApproval,
            ),
          )

          setReuseCount(
            Array.isArray(reuses)
              ? reuses.length
              : 0,
          )

        },
      )
      .catch(() => {

        if (active) {
          setError(true)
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
    return <CircularProgress />
  }


  return (
    <Stack spacing={2}>

      <Typography
        variant="h6"
        sx={{
          fontWeight: 700,
        }}
      >
        Evidence Workspace
      </Typography>


      <Card variant="outlined">
        <CardContent>

          <Stack spacing={1}>

            <Typography>
              Evidence Governance
            </Typography>

            <Typography color="text.secondary">
              QA Approval Required:
              {" "}
              {qaRequired ? "Yes" : "No"}
            </Typography>

            <Typography color="text.secondary">
              Evidence Reuse Relationships:
              {" "}
              {reuseCount}
            </Typography>

            {
              error &&
              <Typography color="error">
                Evidence governance data unavailable.
              </Typography>
            }

          </Stack>

        </CardContent>
      </Card>


      <Card variant="outlined">
        <CardContent>

          <Typography
            variant="subtitle1"
            sx={{
              fontWeight: 700,
            }}
          >
            Evidence Readiness
          </Typography>

          <Typography color="text.secondary">
            Evidence artifacts, requirement mappings, and health indicators will appear here.
          </Typography>

        </CardContent>
      </Card>

    </Stack>
  )
}