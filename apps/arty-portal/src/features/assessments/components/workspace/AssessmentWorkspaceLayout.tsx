import type {
  ReactNode,
} from "react"

import {
  Box,
  Stack,
} from "@mui/material"

import type {
  AssessmentWorkspaceReadModel,
} from "../../../../services/api/assessmentWorkspace"

import AssessmentWorkspaceHeader from "./AssessmentWorkspaceHeader"


interface Props {
  workspace: AssessmentWorkspaceReadModel
  section?: import("./AssessmentWorkspaceSection").AssessmentWorkspaceSection
  children: ReactNode
}


export default function AssessmentWorkspaceLayout({

  children,
}: Props) {

  return (
    <Box
      sx={{
        width: "100%",
        overflowX: "hidden",
        maxWidth: 1600,
        mx: "auto",
        px: {
          xs: 2,
          sm: 3,
          lg: 4,
        },
      }}
    >

      <Stack
  spacing={{
    xs: 2,
    md: 3,
  }}
  sx={{
    width: "100%",
  }}
>

        <AssessmentWorkspaceHeader />

        {children}

      </Stack>

    </Box>
  )
}
