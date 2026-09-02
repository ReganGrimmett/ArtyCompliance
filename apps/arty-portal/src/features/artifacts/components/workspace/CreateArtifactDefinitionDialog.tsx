import {
  Button,
  Dialog,
  DialogActions,
  DialogContent,
  DialogTitle,
  Stack,
  TextField,
} from "@mui/material"

import {
  useState,
} from "react"


type Props = {

  open:boolean

  onClose:()=>void

  onCreate:(input:{
    key:string
    sourceType:string
    sourceOrganizationId:string|null
  })=>Promise<void>

}


export default function CreateArtifactDefinitionDialog(
props:Props,
){

  const [key,setKey] =
    useState("")

  const [sourceType,setSourceType] =
    useState("Tenant")


  const submit = async () => {

    if (!key.trim()) {
      return
    }


    await props.onCreate({

      key:key.trim(),

      sourceType,

      sourceOrganizationId:null,

    })


    setKey("")

  }


  return (

    <Dialog
      open={props.open}
      onClose={props.onClose}
      fullWidth
      maxWidth="sm"
    >

      <DialogTitle>
        Create Artifact Definition
      </DialogTitle>


      <DialogContent>

        <Stack spacing={2} sx={{ mt: 1 }}>

          <TextField
            label="Definition Key"
            value={key}
            onChange={
              event =>
                setKey(
                  event.target.value
                )
            }
            required
          />


          <TextField
            label="Source Type"
            value={sourceType}
            onChange={
              event =>
                setSourceType(
                  event.target.value
                )
            }
          />

        </Stack>

      </DialogContent>


      <DialogActions>

        <Button
          onClick={props.onClose}
        >
          Cancel
        </Button>


        <Button
          variant="contained"
          onClick={submit}
          disabled={!key.trim()}
        >
          Create
        </Button>

      </DialogActions>

    </Dialog>

  )

}
