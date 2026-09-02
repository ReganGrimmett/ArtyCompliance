import {
  Card,
  CardContent,
  Divider,
  Stack,
  Typography,
} from "@mui/material"

import ArtifactUploadSurface from "./ArtifactUploadSurface"


type ArtifactDetail = {

  id:string

  name:string

  status:string

  owner:string

  artifactType?:string

  lifecycleState?:string

  version?:string

  frameworkMappings?:string[]

  evidenceCount?:number

}


type Props = {

  artifact?:ArtifactDetail

  actions?:React.ReactNode

  onUpload?:
    (
      input:{
        file:File
        version:string
        notes:string
      }
    )=>Promise<void>

  onEdit?:()=>void

  onRetire?:()=>void

  onDelete?:()=>void

}


export default function ArtifactDefinitionDetailPanel(
props:Props,
){

const artifact =
props.artifact


if (!artifact){

return (

<Card variant="outlined">

<CardContent>

<Typography>
Select an artifact definition to view details.
</Typography>

</CardContent>

</Card>

)

}


return (

<Stack spacing={2}>


{
props.actions && (
<Stack>
{props.actions}
</Stack>
)
}


<Card variant="outlined">

<CardContent>

<Stack spacing={2}>


<Typography variant="h5">
{artifact.name}
</Typography>


<Typography color="text.secondary">
Artifact definition details
</Typography>


<Divider />


<Typography>
Owner: {artifact.owner}
</Typography>


<Typography>
Type: {artifact.artifactType ?? "Artifact"}
</Typography>


<Typography>
Lifecycle: {artifact.lifecycleState ?? artifact.status}
</Typography>


<Typography>
Version: {artifact.version ?? "1.0"}
</Typography>


</Stack>

</CardContent>

</Card>


<Card variant="outlined">

<CardContent>

<Stack spacing={2}>


<Typography variant="h6">
Artifact Files
</Typography>


<Divider />


<ArtifactUploadSurface

artifactDefinitionId={
artifact.id
}

onUpload={
props.onUpload
}

/>


</Stack>

</CardContent>

</Card>


<Card variant="outlined">

<CardContent>

<Stack spacing={2}>


<Typography variant="h6">
Framework Relationships
</Typography>


{
artifact.frameworkMappings?.length
?
artifact.frameworkMappings.map(
mapping => (

<Typography key={mapping}>
{mapping}
</Typography>

)
)
:
<Typography color="text.secondary">
No framework mappings configured.
</Typography>
}


</Stack>

</CardContent>

</Card>


</Stack>

)

}
