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
  getAssessmentDocuments,
  type AssessmentDocumentWorkspace,
} from "../../../../services/api/documents"


interface Props {
  organizationId: string
  assessmentId: string
}


export default function AssessmentDocumentsWorkspace({
  organizationId,
  assessmentId,
}: Props) {

  const [
    workspace,
    setWorkspace,
  ] = useState<AssessmentDocumentWorkspace | null>(null)


  const [
    loading,
    setLoading,
  ] = useState(true)


  const [
    error,
    setError,
  ] = useState<string | null>(null)


  useEffect(() => {

    let active = true

    setLoading(true)
    setError(null)

    getAssessmentDocuments(
      organizationId,
      assessmentId,
    )
      .then(result => {

        if (active) {
          setWorkspace(result)
        }

      })
      .catch(() => {

        if (active) {
          setError(
            "Unable to load assessment documents."
          )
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
      <Typography>
        Loading documents...
      </Typography>
    )
  }


  if (error) {
    return (
      <Typography color="error">
        {error}
      </Typography>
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
        Documents
      </Typography>


      <Card
        variant="outlined"
      >
        <CardContent>

          <Typography>
            Documents Available:
            {" "}
            {workspace?.documents.length ?? 0}
          </Typography>


        </CardContent>
      </Card>

    </Stack>
  )
}