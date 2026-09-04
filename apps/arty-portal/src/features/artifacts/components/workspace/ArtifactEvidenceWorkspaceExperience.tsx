import {
  useState,
} from "react"


import {
  Alert,
  Button,
  Card,
  CardContent,
  Chip,
  Divider,
  Stack,
  Typography,
} from "@mui/material"


import {
  type ArtifactEvidenceItem,
  createLocalEvidenceItem,
} from "../../models/artifactEvidenceWorkspaceModel"



type Props = {

  organizationId?:string

  artifactDefinitionId?:string

}



export default function ArtifactEvidenceWorkspaceExperience(
props:Props,
){

const [
items,
setItems,
] =
useState<ArtifactEvidenceItem[]>([])



const [
message,
setMessage,
] =
useState<string | null>(null)



function upload(
event:React.ChangeEvent<HTMLInputElement>
){

const file =
event.target.files?.[0]


if(!file){
  return
}


const item =
createLocalEvidenceItem({

artifactDefinitionId:
  props.artifactDefinitionId ?? "",

name:
  file.name,

})


setItems(
current => [
 ...current,
 item,
]
)


setMessage(
"Evidence uploaded and ready for review.",
)

}



return (

<Stack spacing={3}>


<Card
variant="outlined"
>

<CardContent>

<Stack spacing={2}>


<Typography
variant="h6"
sx={{
fontWeight:700,
}}
>
Evidence Management
</Typography>


<Typography
color="text.secondary"
>
Manage artifact evidence requests, uploads, review status, and historical records.
</Typography>


<Divider />


<Button
component="label"
variant="contained"
>
Upload Evidence

<input
hidden
type="file"
onChange={upload}
/>

</Button>


{
message &&
<Alert severity="success">
{message}
</Alert>
}


</Stack>

</CardContent>

</Card>



{
items.length === 0 &&

<Alert severity="info">
No evidence has been uploaded for this artifact.
</Alert>

}



<Stack spacing={2}>

{
items.map(
item => (

<Card
key={item.id}
variant="outlined"
>

<CardContent>

<Stack spacing={2}>


<Stack
direction="row"
sx={{
justifyContent:"space-between",
alignItems:"center",
}}
>

<Typography
variant="subtitle1"
sx={{
fontWeight:700,
}}
>

{item.name}

</Typography>


<Chip
label={item.status}
/>

</Stack>


<Divider />


<Typography>
Source: {item.source}
</Typography>


<Typography>
Uploaded By: {item.uploadedBy}
</Typography>


<Typography
color="text.secondary"
>
{item.uploadedAtUtc}
</Typography>


</Stack>

</CardContent>

</Card>

)

)

}


</Stack>


</Stack>

)

}

