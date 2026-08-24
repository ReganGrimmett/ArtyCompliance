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
  workspace,
  children,
}: Props) {

  return (
    <Box
      sx={{
        width: "100%",
        maxWidth: 1600,
        mx: "auto",
        px: {
          xs: 2,
          sm: 3,
          lg: 4,
        },
      }}
    >

      <Stack spacing={3}>

        <AssessmentWorkspaceHeader
          workspace={workspace}
        />

        {children}

      </Stack>

    </Box>
  )
}
