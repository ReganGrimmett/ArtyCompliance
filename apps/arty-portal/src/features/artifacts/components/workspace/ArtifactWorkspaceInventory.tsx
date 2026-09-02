import {
  Box,
  Card,
  CardContent,
  Chip,
  Stack,
  Typography,
} from "@mui/material"


type ArtifactItem = {

  id:string

  name:string

  owner?:string

  artifactType?:string

  lifecycleState?:string

  version?:string

  frameworkMappings?:string[]

  assessmentUsageCount?:number

}


type Props = {

  artifacts:ArtifactItem[]

  onSelect:(artifact:ArtifactItem)=>void

}


export default function ArtifactWorkspaceInventory(
props:Props,
){

return (

<Stack spacing={2}>

{
props.artifacts.length === 0 && (

<Card variant="outlined">

<CardContent>

<Typography>
No artifact definitions available.
</Typography>

</CardContent>

</Card>

)
}


{
props.artifacts.map(
artifact => (

<Card
key={artifact.id}
variant="outlined"
sx={{
cursor:"pointer",
transition:"box-shadow .2s",
"&:hover":{
boxShadow:3,
},
}}
onClick={
()=>props.onSelect(artifact)
}
>

<CardContent>

<Stack spacing={2}>


<Stack
direction="row"
sx={{
justifyContent:"space-between",
alignItems:"flex-start",
}}
>

<Box>

<Typography
variant="h6"
>
{artifact.name}
</Typography>

<Typography
variant="body2"
>
Owner:
{" "}
{artifact.owner ?? "Not assigned"}
</Typography>

</Box>


<Chip
label={
artifact.lifecycleState ??
"Draft"
}
/>

</Stack>



<Stack
direction="row"
spacing={1}
sx={{
flexWrap:"wrap",
}}
>

<Chip
size="small"
label={
artifact.artifactType ??
"Artifact"
}
/>


<Chip
size="small"
variant="outlined"
label={
artifact.version ??
"v1"
}
/>


<Chip
size="small"
variant="outlined"
label={
`${artifact.assessmentUsageCount ?? 0} assessments`
}
/>


</Stack>



<Box>

<Typography
variant="subtitle2"
>
Framework Coverage
</Typography>


{
artifact.frameworkMappings &&
artifact.frameworkMappings.length > 0
?
(

<Stack
direction="row"
spacing={1}
sx={{
flexWrap:"wrap",
}}
>

{
artifact.frameworkMappings
.slice(0,5)
.map(
mapping => (

<Chip
key={mapping}
size="small"
variant="outlined"
label={mapping}
/>

)
)
}

</Stack>

)
:
(

<Typography
variant="body2"
>
No framework mappings.
</Typography>

)

}

</Box>


</Stack>

</CardContent>

</Card>

)
)

}

</Stack>

)

}
