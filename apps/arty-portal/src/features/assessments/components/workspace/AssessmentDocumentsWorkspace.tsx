import {
  useRef,
  useEffect,
  useMemo,
  useState,
} from "react"

import {
  Stack,
  TextField,
  Typography,
} from "@mui/material"

import {
  getAssessmentDocuments,
  type AssessmentDocumentWorkspace,
} from "../../../../services/api/documents"

import AssessmentDocumentCard from "./AssessmentDocumentCard"
import AssessmentDocumentDetailPanel from "./AssessmentDocumentDetailPanel"


interface Props {
  organizationId: string
  assessmentId: string
  initialDocumentId?: string | null
}


type AssessmentDocumentItem = {
  id?: string
  name?: string
  version?: string
  status?: string
  updated?: string
  locked?: boolean
}


export default function AssessmentDocumentsWorkspace({
  organizationId,
  assessmentId,
  initialDocumentId,
}: Props) {

  const [
    workspace,
    setWorkspace,
  ] = useState<AssessmentDocumentWorkspace | null>(null)

  const [
    selectedDocument,
    setSelectedDocument,
  ] = useState<AssessmentDocumentItem | null>(null)

  const [
    search,
    setSearch,
  ] = useState("")

  const [
    loading,
    setLoading,
  ] = useState(true)

  const [
    error,
    setError,
  ] = useState<string | null>(null)


    const appliedInitialDocumentIdRef =
    useRef<string | null>(null)

  /*
   * Step 234D.1S.E.3F.5F.1
   *
   * Consume record focus from the canonical Assessment
   * Documents collection. Do not synthesize or fetch a record
   * that the current Assessment projection did not authorize.
   */
  useEffect(() => {
    if (
      !initialDocumentId ||
      loading ||
      appliedInitialDocumentIdRef.current ===
        initialDocumentId
    ) {
      return
    }

    appliedInitialDocumentIdRef.current =
      initialDocumentId

    const availableDocuments =
      (
        workspace?.documents ?? []
      ) as AssessmentDocumentItem[]

    setSelectedDocument(
      availableDocuments.find(
        document =>
          document.id ===
          initialDocumentId,
      ) ?? null,
    )
  }, [
    initialDocumentId,
    loading,
    workspace,
  ])

useEffect(() => {

    let active = true

    getAssessmentDocuments(
      organizationId,
      assessmentId,
    )
      .then(result => {

        if (active) {
          setError(null)
          setWorkspace(result)
        }

      })
      .catch(() => {

        if (active) {
          setError(
            "Unable to load assessment documents.",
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


  const documents =
    useMemo(
      () =>
        ((workspace?.documents ?? []) as AssessmentDocumentItem[])
          .filter(document =>
            !search ||
            document.name
              ?.toLowerCase()
              .includes(
                search.toLowerCase(),
              ),
          ),
      [
        workspace,
        search,
      ],
    )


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


      <TextField
        label="Search documents"
        value={search}
        onChange={(event) =>
          setSearch(
            event.target.value,
          )
        }
      />


      <Stack spacing={2}>

        {
          documents.map((document, index) => (

            <div
              key={
                document.id ??
                index
              }
              onClick={() =>
                setSelectedDocument(
                  document,
                )
              }
            >

              <AssessmentDocumentCard
                name={
                  document.name ??
                  "Untitled Document"
                }
                version={
                  document.version ??
                  "1.0"
                }
                status={
                  document.status ??
                  "Draft"
                }
                updated={
                  document.updated ??
                  "Unknown"
                }
                locked={
                  document.locked
                }
              />

            </div>

          ))
        }

      </Stack>


      {
        selectedDocument &&
        <AssessmentDocumentDetailPanel
          name={
            selectedDocument.name ??
            "Untitled Document"
          }
          version={
            selectedDocument.version ??
            "1.0"
          }
          status={
            selectedDocument.status ??
            "Draft"
          }
          locked={
            selectedDocument.locked
          }
        />
      }


    </Stack>
  )
}
