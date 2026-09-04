import {
  Box,
  Card,
  CardContent,
  Chip,
  Divider,
  Stack,
  Typography,
} from "@mui/material"


export type ArtifactInventoryView =
  | "card"
  | "table"


export type ArtifactInventoryFilter = {

  query?:string

  lifecycleState?:string

  artifactType?:string

}


type ArtifactItem = {

  id:string

  name:string

  owner?:string

  artifactType?:string

  lifecycleState?:string

  version?:string

  frameworkMappings?:string[]

  assessmentUsageCount?:number

  evidenceCount?:number

  lastUpdated?:string

}


type Props = {

  artifacts:ArtifactItem[]

  view?:ArtifactInventoryView

  filter?:ArtifactInventoryFilter

  selectedArtifactId?:string

  onSelect:(artifact:ArtifactItem)=>void

}


function matchesFilter(
artifact:ArtifactItem,
filter?:ArtifactInventoryFilter,
){

if(!filter){
return true
}

const query =
filter.query?.toLowerCase()


if(
query &&
!artifact.name.toLowerCase().includes(query)
){
return false
}


if(
filter.lifecycleState &&
artifact.lifecycleState !== filter.lifecycleState
){
return false
}


if(
filter.artifactType &&
artifact.artifactType !== filter.artifactType
){
return false
}


return true

}


function LifecycleChip(
{
state,
}:{
state?:string
}
){

return (

<Chip

size="small"

label={
state ?? "Draft"
}

/>

)

}


function ArtifactCard(
{
artifact,
onSelect,
selected,
}:{
artifact:ArtifactItem
onSelect:(artifact:ArtifactItem)=>void
selected?:boolean
}
){

return (

<Card

variant="outlined"

sx={{
cursor:"pointer",
height:"100%",
transition:"0.2s",
border:
selected
?
"2px solid"
:
undefined,
"&:hover":{
boxShadow:4,
transform:"translateY(-2px)",
},
}}

onClick={() =>
onSelect(artifact)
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

sx={{ fontWeight:600 }}

>

{artifact.name}

</Typography>


<Typography
variant="body2"
>
Owner: {artifact.owner ?? "Unassigned"}
</Typography>

<Typography
variant="body2"
>
Type: {artifact.artifactType ?? "Artifact"}
</Typography>

<Typography
variant="body2"
>
Version: {artifact.version ?? "1.0"}
</Typography>

<Typography
variant="body2"
>
Assessment Usage: {artifact.assessmentUsageCount ?? 0}
</Typography>

<Typography
variant="body2"
>
Evidence Items: {artifact.evidenceCount ?? 0}
</Typography>

</Box>


<LifecycleChip

state={
artifact.lifecycleState
}

/>

</Stack>


<Divider /><Box>

<Typography

variant="subtitle2"

>

Framework Coverage

</Typography>


<Stack

direction="row"

spacing={1}

sx={{
flexWrap:"wrap",
mt:1,
}}

>

{

artifact.frameworkMappings
?.slice(0,5)
.map(
framework => (

<Chip

key={framework}

size="small"

variant="outlined"

label={framework}

/>

)

)

}


{

(!artifact.frameworkMappings ||
artifact.frameworkMappings.length === 0)

&&

<Typography variant="body2">

No mappings

</Typography>

}

</Stack>

</Box>


<Typography variant="caption">

Updated:
{" "}
{artifact.lastUpdated ?? "Unknown"}

</Typography>


</Stack>

</CardContent>

</Card>

)

}


export default function ArtifactWorkspaceInventory(
props:Props,
){

const artifacts =
props.artifacts.filter(
artifact =>
matchesFilter(
artifact,
props.filter,
)
)


if(
artifacts.length === 0
){

return (

<Typography>

No artifact definitions match the current view.

</Typography>

)

}


return (

<Stack spacing={2}>

{

artifacts.map(
artifact => (

<ArtifactCard

key={artifact.id}

artifact={artifact}

onSelect={
props.onSelect
}

selected={
props.selectedArtifactId === artifact.id
}

/>

)

)

}

</Stack>

)

}

