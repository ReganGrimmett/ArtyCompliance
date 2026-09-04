import {
 Card,
 CardContent,
 Divider,
 Stack,
 Typography,
 Chip,
} from "@mui/material"

import type {
 ArtifactDetail,
} from "../../models/artifactDetailModel"


type Props = {

 artifact?:ArtifactDetail

}


export default function ArtifactDetailPanel(
props:Props,
){

const artifact =
props.artifact


if(!artifact){

return (

<Card variant="outlined">

<CardContent>

<Typography>
Select an artifact to view details.
</Typography>

</CardContent>

</Card>

)

}


return (

<Card variant="outlined">

<CardContent>

<Stack spacing={2}>


<Typography
sx={{
fontWeight:700,
}}
>
Artifact Details
</Typography>


<Divider />


<Typography>
{artifact.name}
</Typography>


<Typography color="text.secondary">
{artifact.description}
</Typography>


<Stack
direction="row"
spacing={1}
>

<Chip
label={
artifact.ownerType
}
/>

<Chip
label={
`Version ${artifact.version}`
}
/>

</Stack>


<Typography>
Framework Mappings:
{" "}
{artifact.frameworkMappings}
</Typography>


<Typography>
Assessment Usage:
{" "}
{artifact.assessmentMappings}
</Typography>


</Stack>

</CardContent>

</Card>

)

}

