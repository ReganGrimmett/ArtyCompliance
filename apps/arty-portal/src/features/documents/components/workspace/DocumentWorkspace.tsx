import {
  Box,
} from "@mui/material"

import type {
  DocumentWorkspaceState,
} from "../../models/documentWorkspaceModel"

import DocumentWorkspaceHeader from "./DocumentWorkspaceHeader"
import DocumentWorkspaceOverview from "./DocumentWorkspaceOverview"


interface Props {
  document: DocumentWorkspaceState
}


export default function DocumentWorkspace({
  document,
}: Props) {

  return (
    <Box>

      <DocumentWorkspaceHeader
        document={document}
      />

      <DocumentWorkspaceOverview />

    </Box>
  )
}
