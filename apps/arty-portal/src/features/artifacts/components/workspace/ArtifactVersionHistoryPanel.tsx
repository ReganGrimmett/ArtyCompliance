import {
  Card,
  CardContent,
  Chip,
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

}


export default function ArtifactVersionHistoryPanel(
props:Props,
){

const [
versions,
setVersions,
] =
useState<ArtifactDefinitionVersionSummary[]>([])


const [
loading,
setLoading,
] =
useState(false)


useEffect(()=>{

if(
!props.organizationId ||
!props.artifactDefinitionId
){
return
}

setLoading(true)

listArtifactDefinitionVersions(
  props.organizationId,
  props.artifactDefinitionId,
)
.then(
  setVersions,
)
.finally(
  () => setLoading(false),
)

},[
props.organizationId,
props.artifactDefinitionId,
])


return (

<Card variant="outlined">

<CardContent>

<Stack spacing={2}>


<Typography
sx={{
fontWeight:700,
}}
>
Version History
</Typography>


<Typography
color="text.secondary"
variant="body2"
>
Immutable published artifact versions and historical change records.
</Typography>


<Divider />


{
loading && (

<Typography>
Loading versions...
</Typography>

)
}


{
!loading &&
versions.length === 0 && (

<Typography
color="text.secondary"
>
No published versions available.
</Typography>

)

}


{
versions.map(
(version,index)=>(

<Stack
key={version.id}
spacing={1}
>

<Stack
direction="row"
sx={{
justifyContent:"space-between",
alignItems:"center",
}}
>

<Typography
sx={{
fontWeight:600,
}}
>
Version {version.versionNumber}
</Typography>


{
index === 0 && (

<Chip
label="Latest"
size="small"
/>

)

}

</Stack>


<Typography
variant="body2"
>
{version.name}
</Typography>


<Typography
variant="body2"
color="text.secondary"
>
Fingerprint:
{" "}
{version.fingerprint}
</Typography>


<Typography
variant="body2"
color="text.secondary"
>
Published:
{" "}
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

