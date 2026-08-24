import {
  useState,
} from "react"

import {
  Box,
  Stack,
  Typography,
} from "@mui/material"

import AssessmentDocumentCard from "./AssessmentDocumentCard"

import AssessmentDocumentDetailPanel from "./AssessmentDocumentDetailPanel"


interface DocumentItem {
  name: string
  version: string
  status: string
  updated: string
  locked?: boolean
}


const documents: DocumentItem[] = [
  {
    name: "System Security Plan",
    version: "1.0",
    status: "Draft",
    updated: "Current assessment session",
  },
  {
    name: "Assessment Evidence Package",
    version: "1.0",
    status: "Pending Review",
    updated: "Current assessment session",
    locked: true,
  },
  {
    name: "Policies and Procedures",
    version: "1.0",
    status: "Approved",
    updated: "Current assessment session",
  },
]


export default function AssessmentDocumentsWorkspace() {

  const [
    selected,
    setSelected,
  ] = useState<DocumentItem>(documents[0])


  return (
    <Stack spacing={2}>

      <Typography
        variant="h6"
        sx={{
          fontWeight: 700,
        }}
      >
        Assessment Documents
      </Typography>


      <Box
        sx={{
          display: "grid",
          gridTemplateColumns: {
            xs: "1fr",
            lg: "1fr 1fr",
          },
          gap: 2,
        }}
      >

        <Stack spacing={2}>

          {
            documents.map(document => (
              <Box
                key={document.name}
                onClick={() => setSelected(document)}
                sx={{
                  cursor: "pointer",
                }}
              >

                <AssessmentDocumentCard
                  name={document.name}
                  version={document.version}
                  status={document.status}
                  updated={document.updated}
                  locked={document.locked}
                />

              </Box>
            ))
          }

        </Stack>


        <AssessmentDocumentDetailPanel
          name={selected.name}
          version={selected.version}
          status={selected.status}
          locked={selected.locked}
        />

      </Box>

    </Stack>
  )
}