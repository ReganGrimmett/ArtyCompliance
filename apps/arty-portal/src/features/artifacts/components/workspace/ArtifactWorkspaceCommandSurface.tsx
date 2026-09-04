import {
  Button,
  Card,
  CardContent,
  Stack,
  Typography,
} from "@mui/material"


type Props = {

  selected?:boolean

  onCreate?:()=>void

  onUpload?:()=>void

  onPublish?:()=>void

  onRetire?:()=>void

}


export default function ArtifactWorkspaceCommandSurface(
props:Props,
){

return (

<Card
variant="outlined"
>

<CardContent>

<Stack spacing={2}>


<Stack>

<Typography
variant="subtitle1"
sx={{
fontWeight:700,
}}
>
Artifact Commands
</Typography>


<Typography
color="text.secondary"
>
Create, manage, publish, and maintain governed artifacts.
</Typography>

</Stack>


<Stack
direction="row"
spacing={1}
sx={{
flexWrap:"wrap",
}}
>


<Button
variant="contained"
onClick={props.onCreate}
>
Create Artifact
</Button>


<Button
variant="outlined"
disabled={!props.selected}
onClick={props.onUpload}
>
Upload Evidence
</Button>


<Button
variant="outlined"
disabled={!props.selected}
onClick={props.onPublish}
>
Publish
</Button>


<Button
variant="outlined"
disabled={!props.selected}
onClick={props.onRetire}
>
Retire
</Button>


</Stack>


</Stack>

</CardContent>

</Card>

)

}
