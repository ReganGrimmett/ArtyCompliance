
import {
  useState,
} from "react"

import {
  Button,
  Stack,
  Snackbar,
  Alert,

} from "@mui/material"

import {
  createArtifactWorkspaceDefinition,
  createArtifactWorkspaceArtifact,
} from "../../models/artifactWorkspaceCommands"

import {
  retireArtifactDefinition,
} from "../../../../services/api/artifactDefinitions"



type PendingAction =
  | "create"
  | "upload"
  | "retire"
  | null


type Props = {

  organizationId:string

  assessmentId?:string

  selectedDefinitionId?:string

  selectedConcurrencyToken?:string

  onRefresh?:() => Promise<void> | void

}


export default function ArtifactWorkspaceActionToolbar(
  props:Props,
){

  const [
    pendingAction,
    setPendingAction,
  ] =
  useState<PendingAction>(null)


  const [
    error,
    setError,
  ] =
  useState<string | null>(null)


  const execute =
    async (
      action:Exclude<PendingAction,null>,
    ) => {

      setPendingAction(action)

      setError(null)

      try {

        if (
          action === "create"
        ){

          await createArtifactWorkspaceDefinition(
            props.organizationId,
            {
              key:
                `artifact-${Date.now()}`,
              sourceType:
                "Provider",
              sourceOrganizationId:
                props.organizationId,
            },
          )

        }


        if (
          action === "upload"
        ){

          if (
            !props.assessmentId
          ){

            throw new Error(
              "Assessment context required for artifact creation.",
            )

          }

          await createArtifactWorkspaceArtifact()

        }


        if (
          action === "retire"
        ){

          if(
            !props.organizationId ||
            !props.selectedDefinitionId ||
            !props.selectedConcurrencyToken
          ){

            throw new Error(
              "Select an artifact definition before retiring."
            )

          }


          const confirmed =
            window.confirm(
              "Retire this artifact definition?"
            )


          if(!confirmed){
            return
          }


          await retireArtifactDefinition(
            props.organizationId,
            props.selectedDefinitionId,
            props.selectedConcurrencyToken,
          )

        }


        await props.onRefresh?.()

      }
      catch (caught){

        setError(
          caught instanceof Error
            ? caught.message
            : "Artifact action failed.",
        )

      }
      finally {

        setPendingAction(null)

      }

    }


  return (
    <>

      <Stack
        direction="row"
        spacing={1}
        sx={{
          flexWrap:"wrap",
        }}
      >


        <Button
          variant="outlined"
          disabled={
            pendingAction !== null
          }
          onClick={() =>
            execute("upload")
          }
        >
          Upload Artifact
        </Button>


        <Button
          variant="outlined"
          disabled={
            pendingAction !== null
          }
          onClick={() =>
            execute("retire")
          }
        >
          Retire Definition
        </Button>

      </Stack>





      <Snackbar
        open={
          error !== null
        }
        autoHideDuration={
          7000
        }
        onClose={() =>
          setError(null)
        }
      >

        <Alert
          severity="error"
          variant="filled"
        >
          {error}
        </Alert>

      </Snackbar>

    </>
  )

}

