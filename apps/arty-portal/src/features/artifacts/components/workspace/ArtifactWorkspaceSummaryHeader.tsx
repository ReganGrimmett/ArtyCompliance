import {
  Box,
  Card,
  CardContent,
  Chip,
  Stack,
  Typography,
} from "@mui/material"


type Props = {

  name:string

  status:string

  sourceType:string

  version?:string

}


export default function ArtifactWorkspaceSummaryHeader(
props:Props,
){

return (

<Stack spacing={2}>


<Box>

<Typography
variant="h4"
sx={{
fontWeight:700,
}}
>

{props.name}

</Typography>


<Typography
color="text.secondary"
>
Artifact Definition Workspace
</Typography>

</Box>



<Stack
direction="row"
spacing={2}
sx={{
flexWrap:"wrap",
}}
>


<Card
variant="outlined"
>

<CardContent>

<Typography
variant="caption"
color="text.secondary"
>
Lifecycle
</Typography>

<Typography>
{props.status}
</Typography>

</CardContent>

</Card>



<Card
variant="outlined"
>

<CardContent>

<Typography
variant="caption"
color="text.secondary"
>
Source Type
</Typography>

<Typography>
{props.sourceType}
</Typography>

</CardContent>

</Card>



<Card
variant="outlined"
>

<CardContent>

<Typography
variant="caption"
color="text.secondary"
>
Version
</Typography>

<Typography>
{props.version ?? "Draft"}
</Typography>

</CardContent>

</Card>



<Chip
label={props.status}
/>


</Stack>


</Stack>

)

}

