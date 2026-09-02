import CreateArtifactDefinitionDialog from "./CreateArtifactDefinitionDialog"
import {
  useState,
} from "react"

import {
  Button,
  Stack,
  Snackbar,
  Alert,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
} from "@mui/material"

import {
  createArtifactWorkspaceDefinition,
  createArtifactWorkspaceArtifact,
  retireArtifactWorkspaceDefinition,
} from "../../models/artifactWorkspaceCommands"


type PendingAction =
  | "create"
  | "upload"
  | "delete"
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


  const [
    confirmRetire,
    setConfirmRetire,
  ] =
  useState(false)


  const [
    createDialogOpen,
    setCreateDialogOpen,
  ] =
  useState(false)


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
          action === "delete"
        ){

          if (
            !props.selectedDefinitionId ||
            !props.selectedConcurrencyToken
          ){

            throw new Error(
              "Select an artifact definition before retiring.",
            )

          }

          await retireArtifactWorkspaceDefinition(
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
          variant="contained"
          disabled={
            pendingAction !== null
          }
          onClick={() =>
            setCreateDialogOpen(true)
          }
        >
          Create Definition
        </Button>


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
            setConfirmRetire(true)
          }
        >
          Retire Definition
        </Button>

      </Stack>


      <CreateArtifactDefinitionDialog

        open={
          createDialogOpen
        }

        onClose={() =>
          setCreateDialogOpen(false)
        }

        onCreate={
          async (draft) => {

            await createArtifactWorkspaceDefinition(
              props.organizationId,
              {
                sourceType:
                  "Provider",

                draft,
              },
            )

            await props.onRefresh?.()

          }
        }

      />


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


      <Dialog
        open={confirmRetire}
        onClose={() =>
          setConfirmRetire(false)
        }
      >

        <DialogTitle>
          Retire Artifact Definition?
        </DialogTitle>


        <DialogContent>
          This will retire the definition while preserving
          historical references and audit history.
        </DialogContent>


        <DialogActions>

          <Button
            onClick={() =>
              setConfirmRetire(false)
            }
          >
            Cancel
          </Button>


          <Button
            variant="contained"
            onClick={() => {

              setConfirmRetire(false)

              execute("delete")

            }}
          >
            Retire
          </Button>

        </DialogActions>

      </Dialog>

    </>
  )

}
