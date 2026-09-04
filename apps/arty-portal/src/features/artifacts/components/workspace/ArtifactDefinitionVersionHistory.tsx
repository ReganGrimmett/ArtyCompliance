import {
  Card,
  CardContent,
  Divider,
  Stack,
  Typography,
} from "@mui/material"

import {
  useEffect,
  useState,
} from "react"

import {
  listArtifactDefinitionVersions,
  type ArtifactDefinitionVersionSummary,
} from "../../../../services/api/artifactDefinitions"


type Props = {

  organizationId:string

  artifactDefinitionId:string

  onSelectVersion?:
    (
      version:ArtifactDefinitionVersionSummary
    )=>void

}


export default function ArtifactDefinitionVersionHistory(
props:Props,
){

const [
versions,
setVersions,
] =
useState<ArtifactDefinitionVersionSummary[]>([])


const [
selectedVersionId,
setSelectedVersionId,
] =
useState<string | null>(null)


useEffect(()=>{

if(
!props.organizationId ||
!props.artifactDefinitionId
){
return
}

listArtifactDefinitionVersions(
props.organizationId,
props.artifactDefinitionId,
)
.then(setVersions)

},[
props.organizationId,
props.artifactDefinitionId,
])


return (

<Card variant="outlined">

<CardContent>

<Stack spacing={2}>

<Typography variant="h6">
Version History
</Typography>

<Divider />


{
versions.length === 0
?
<Typography color="text.secondary">
No published versions available.
</Typography>
:
versions.map(
version => (

<Stack
key={version.id}
spacing={0.5}
onClick={() => {

setSelectedVersionId(version.id)

props.onSelectVersion?.(version)

}}
sx={{
cursor:"pointer",
padding:1,
borderRadius:1,
border:
selectedVersionId === version.id
?
"1px solid"
:
"1px solid transparent",
}}
>

<Typography>
Version {version.versionNumber}
</Typography>

<Typography variant="body2" color="text.secondary">
{version.name}
</Typography>

<Typography variant="body2">
Fingerprint: {version.fingerprint}
</Typography>

<Typography variant="body2">
Published:
{` `}
{version.publishedAtUtc}
</Typography>

</Stack>

)
)

}


</Stack>

</CardContent>

</Card>

)

}

