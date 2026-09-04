import {
  Box,
  Chip,
  Stack,
  Typography,
} from "@mui/material"


type Props = {

  artifactName:string

  artifactStatus:string

}


export default function ArtifactWorkspaceContextBar(
props:Props,
){

return (

<Box
sx={{
borderBottom:"1px solid",
borderColor:"divider",
pb:2,
}}
>

<Stack
direction="row"
spacing={2}
sx={{
alignItems:"center",
flexWrap:"wrap",
}}
>


<Typography
variant="h6"
sx={{
fontWeight:700,
}}
>
{props.artifactName}
</Typography>


<Chip
label={props.artifactStatus}
/>


</Stack>

</Box>

)

}
