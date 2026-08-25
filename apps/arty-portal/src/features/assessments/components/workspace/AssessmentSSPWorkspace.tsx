import {
  useEffect,
  useMemo,
  useState,
} from "react"

import {
  Button,
  Card,
  CardContent,
  Chip,
  Divider,
  Stack,
  Typography,
} from "@mui/material"

import {
  getAssessmentSsp,
  getAssessmentSspEditingState,
  generateAssessmentSsp,
} from "../../../../services/api/ssp"

import AssessmentSSPEditor from "./AssessmentSSPEditor"


interface Props {
  organizationId: string
  assessmentId: string
}


const defaultSections = [
  {
    id: "system-description",
    title: "System Description",
    status: "Complete",
  },
  {
    id: "security-controls",
    title: "Security Controls",
    status: "In Progress",
  },
  {
    id: "implementation",
    title: "Implementation Statements",
    status: "Draft",
  },
  {
    id: "attachments",
    title: "Attachments",
    status: "Pending",
  },
]


export default function AssessmentSSPWorkspace({
  organizationId,
  assessmentId,
}: Props) {

  const [
    ssp,
    setSsp,
  ] = useState<Record<string, unknown> | null>(null)

  const [
    editingState,
    setEditingState,
  ] = useState<Record<string, unknown> | null>(null)

  const [
    loading,
    setLoading,
  ] = useState(true)

  const [
    activeSection,
    setActiveSection,
  ] = useState(defaultSections[0])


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


  const sections =
    useMemo(
      () => defaultSections,
      [],
    )


  async function handleGenerate() {

    await generateAssessmentSsp(
      organizationId,
      assessmentId,
      {},
    )

    const refreshed =
      await getAssessmentSsp(
        organizationId,
        assessmentId,
      )

    setSsp(refreshed)
  }


  if (loading) {
    return (
      <Typography>
        Loading SSP...
      </Typography>
    )
  }


  return (
    <Stack spacing={2}>

      <Stack
        direction="row"
        sx={{
          justifyContent: "space-between",
          alignItems: "center",
        }}
      >

        <Typography
          variant="h6"
          sx={{
            fontWeight: 700,
          }}
        >
          System Security Plan
        </Typography>


        <Button
          variant="outlined"
          onClick={handleGenerate}
        >
          Generate Template
        </Button>

      </Stack>


      <Card variant="outlined">

        <CardContent>

          <Stack spacing={1}>

            <Typography>
              SSP Status
            </Typography>

            <Chip
              label={
                ssp
                  ? "Initialized"
                  : "Not Initialized"
              }
            />


            <Typography
              variant="body2"
              color="text.secondary"
            >
              Editing:
              {" "}
              {
                editingState
                  ? "Available"
                  : "Unavailable"
              }
            </Typography>


          </Stack>

        </CardContent>

      </Card>


      <Stack
        direction="row"
        spacing={2}
        sx={{
          alignItems: "stretch",
        }}
      >

        <Card
          variant="outlined"
          sx={{
            width: 300,
          }}
        >

          <CardContent>

            <Typography
              sx={{
                fontWeight: 700,
                mb: 2,
              }}
            >
              SSP Sections
            </Typography>


            <Stack spacing={1}>

              {
                sections.map(section => (

                  <Button
                    key={section.id}
                    variant={
                      activeSection.id === section.id
                        ? "contained"
                        : "outlined"
                    }
                    onClick={() =>
                      setActiveSection(section)
                    }
                  >

                    {section.title}

                  </Button>

                ))
              }

            </Stack>


          </CardContent>

        </Card>


        <Divider
          orientation="vertical"
          flexItem
        />


        <Stack
          sx={{
            flex: 1,
          }}
        >

          <AssessmentSSPEditor
            sectionTitle={
              activeSection.title
            }
          />


          <Typography
            variant="body2"
            color="text.secondary"
            sx={{
              mt: 1,
            }}
          >
            Version history and approval workflow remain governed by SSP backend records.
          </Typography>

        </Stack>


      </Stack>


    </Stack>
  )
}
