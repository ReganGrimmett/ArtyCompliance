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
  getAssessmentSsp,
  getAssessmentSspEditingState,
} from "../../../../services/api/ssp"


interface Props {
  organizationId: string
  assessmentId: string
}


export default function AssessmentSSPWorkspace({
  organizationId,
  assessmentId,
}: Props) {

  const [
    ssp,
    setSsp,
  ] = useState<any>(null)

  const [
    editingState,
    setEditingState,
  ] = useState<any>(null)

  const [
    loading,
    setLoading,
  ] = useState(true)


  useEffect(() => {

    let active = true

    Promise.all([
      getAssessmentSsp(
        organizationId,
        assessmentId,
      ),
      getAssessmentSspEditingState(
        organizationId,
        assessmentId,
      ),
    ])
      .then(
        ([
          sspResult,
          editingResult,
        ]) => {

          if (!active) {
            return
          }

          setSsp(sspResult)
          setEditingState(editingResult)

        },
      )
      .catch(() => {

        if (active) {
          setSsp(null)
          setEditingState(null)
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
    <Stack spacing={2}>

      <Typography
        variant="h6"
        sx={{
          fontWeight: 700,
        }}
      >
        System Security Plan
      </Typography>


      <Card
        variant="outlined"
      >
        <CardContent>

          <Typography>
            SSP Status
          </Typography>

          <Typography
            color="text.secondary"
          >
            {
              ssp
                ? "SSP data loaded"
                : "No SSP initialized"
            }
          </Typography>


          <Typography
            sx={{
              mt: 1,
            }}
          >
            Editing State:
            {
              editingState
                ? " Available"
                : " Not available"
            }
          </Typography>

        </CardContent>
      </Card>


    </Stack>
  )
}