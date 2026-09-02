import {
  Stack,
  Button,
} from "@mui/material"


type Props = {

  disabled?:boolean

  onEdit:()=>void

  onRetire:()=>void

  onDelete:()=>void

}


export default function ArtifactLifecycleActions(
  props:Props,
){

  return (

    <Stack
      direction="row"
      spacing={1}
      sx={{
        flexWrap:"wrap",
      }}
    >

      <Button
        variant="outlined"
        disabled={props.disabled}
        onClick={props.onEdit}
      >
        Edit Definition
      </Button>


      <Button
        variant="outlined"
        disabled={props.disabled}
        onClick={props.onRetire}
      >
        Retire Definition
      </Button>


      <Button
        color="error"
        variant="outlined"
        disabled={props.disabled}
        onClick={props.onDelete}
      >
        Delete Definition
      </Button>

    </Stack>

  )

}
