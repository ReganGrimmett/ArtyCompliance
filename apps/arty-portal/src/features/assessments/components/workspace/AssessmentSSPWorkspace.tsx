import {
  useState,
} from "react"

import {
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"

import AssessmentSSPEditor from "./AssessmentSSPEditor"

import AssessmentSSPSectionStatus from "./AssessmentSSPSectionStatus"


interface SSPSection {
  id: string
  title: string
}


const sections: SSPSection[] = [
  {
    id: "system",
    title: "System Description",
  },
  {
    id: "access",
    title: "Access Control",
  },
  {
    id: "configuration",
    title: "Configuration Management",
  },
  {
    id: "incident",
    title: "Incident Response",
  },
]


export default function AssessmentSSPWorkspace() {

  const [
    selected,
    setSelected,
  ] = useState(sections[0])

  const sectionStatus = sections.map(section => ({
    title: section.title,
    status:
      section.id === selected.id
        ? "Draft"
        : "Complete",
  }))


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

          <Typography
            variant="subtitle1"
            sx={{
              fontWeight: 700,
            }}
          >
            SSP Status
          </Typography>


          <Typography
            variant="body2"
            color="text.secondary"
          >
            Version 1.0 Ã‚Â· Draft
          </Typography>


        </CardContent>

      </Card>


      <Stack
        direction={{
          xs: "column",
          lg: "row",
        }}
        spacing={2}
      >


        <Card
          variant="outlined"
          sx={{
            minWidth: {
              lg: 280,
            },
          }}
        >

          <CardContent>

            <Typography
              variant="subtitle1"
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
                  <Typography
                    key={section.id}
                    variant="body2"
                    onClick={() => setSelected(section)}
                    sx={{
                      cursor: "pointer",
                      fontWeight:
                        selected.id === section.id
                          ? 700
                          : 400,
                    }}
                  >
                    {section.title}
                  </Typography>
                ))
              }

            </Stack>

          </CardContent>

        </Card>


        <Card
          variant="outlined"
          sx={{
            flex: 1,
          }}
        >

          <CardContent>

            <Stack spacing={2}>


              <Typography
                variant="subtitle1"
                sx={{
                  fontWeight: 700,
                }}
              >
                {selected.title}
              </Typography>


              <AssessmentSSPEditor
                sectionTitle={selected.title}
              />


              <AssessmentSSPSectionStatus
              sections={sectionStatus}
            />


              <Typography
                variant="subtitle2"
                sx={{
                  fontWeight: 700,
                }}
              >
                Related Requirements
              </Typography>


              <Typography variant="body2">
                AC.L2-3.1.1
              </Typography>


              <Typography variant="body2">
                AC.L2-3.1.2
              </Typography>


              <Typography
                variant="subtitle2"
                sx={{
                  fontWeight: 700,
                }}
              >
                Related Evidence
              </Typography>


              <Typography
                variant="body2"
                color="text.secondary"
              >
                Linked artifacts and evidence will appear here.
              </Typography>


            </Stack>


          </CardContent>

        </Card>


      </Stack>


    </Stack>
  )
}
