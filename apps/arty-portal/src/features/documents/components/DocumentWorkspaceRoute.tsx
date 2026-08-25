import {
  useState,
} from "react"

import {
  Box,
} from "@mui/material"

import {
  DocumentWorkspaceProvider,
} from "./workspace/DocumentWorkspaceContext"

import DocumentWorkspaceNavigation from "./workspace/DocumentWorkspaceNavigation"

import DocumentWorkspaceContent from "./workspace/DocumentWorkspaceContent"

import DocumentWorkspaceHeader from "./workspace/DocumentWorkspaceHeader"

import type {
  DocumentWorkspaceState,
} from "../models/documentWorkspaceModel"


interface Props {
  document: DocumentWorkspaceState
}


export default function DocumentWorkspaceRoute({
  document,
}: Props) {

  const [
    section,
    setSection,
  ] = useState<import('./workspace/DocumentWorkspaceSection').DocumentWorkspaceSection>("overview")


  return (
    <DocumentWorkspaceProvider
      value={{
        document,
        section,
        canEdit:true,
      }}
    >

      <Box>

        <DocumentWorkspaceHeader
          document={document}
        />


        <DocumentWorkspaceNavigation
          value={section}
          onChange={setSection}
        />


        <DocumentWorkspaceContent />

      </Box>

    </DocumentWorkspaceProvider>
  )
}
