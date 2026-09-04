import {
  useState,
} from "react"


import {
  Alert,
  Button,
  Card,
  CardContent,
  Divider,
  Stack,
  TextField,
  Typography,
} from "@mui/material"


import {
  type ArtifactDefinitionStudioDraft,
} from "../../models/artifactDefinitionStudioModel"



type Props = {

  initialValue?:Partial<ArtifactDefinitionStudioDraft>

  onSave?:
    (
      value:ArtifactDefinitionStudioDraft
    )=>Promise<void>|void

}



export default function ArtifactDefinitionStudio(
props:Props,
){

const [
draft,
setDraft,
] =
useState<ArtifactDefinitionStudioDraft>({
name:
 props.initialValue?.name ?? "",

description:
 props.initialValue?.description ?? "",

artifactType:
 props.initialValue?.artifactType ?? "",

requirementLevel:
 props.initialValue?.requirementLevel ?? "",

collectionMethod:
 props.initialValue?.collectionMethod ?? "",

owner:
 props.initialValue?.owner ?? "",

reviewFrequency:
 props.initialValue?.reviewFrequency ?? "",

})


const [
saved,
setSaved,
] =
useState(false)



function update(
field:keyof ArtifactDefinitionStudioDraft,
value:string,
){

setDraft(
current => ({
...current,
[field]:value,
})
)

setSaved(false)

}



async function save(){

await props.onSave?.(
draft
)

setSaved(true)

}



return (

<Card
variant="outlined"
>

<CardContent>

<Stack spacing={3}>


<Typography
variant="h6"
sx={{
fontWeight:700,
}}
>
Artifact Definition Studio
</Typography>


<Typography
color="text.secondary"
>
Configure governed artifact requirements, ownership, and collection rules.
</Typography>


<Divider />


<TextField
label="Artifact Name"
value={draft.name}
onChange={
event =>
update(
"name",
event.target.value
)
}
/>


<TextField
label="Description"
multiline
minRows={3}
value={draft.description}
onChange={
event =>
update(
"description",
event.target.value
)
}
/>


<TextField
label="Artifact Type"
value={draft.artifactType}
onChange={
event =>
update(
"artifactType",
event.target.value
)
}
/>


<TextField
label="Requirement Level"
value={draft.requirementLevel}
onChange={
event =>
update(
"requirementLevel",
event.target.value
)
}
/>


<TextField
label="Collection Method"
value={draft.collectionMethod}
onChange={
event =>
update(
"collectionMethod",
event.target.value
)
}
/>


<TextField
label="Owner"
value={draft.owner}
onChange={
event =>
update(
"owner",
event.target.value
)
}
/>


<TextField
label="Review Frequency"
value={draft.reviewFrequency}
onChange={
event =>
update(
"reviewFrequency",
event.target.value
)
}
/>


<Button
variant="contained"
onClick={save}
>
Save Draft
</Button>


{
saved &&
<Alert severity="success">
Draft saved.
</Alert>
}


</Stack>

</CardContent>

</Card>

)

}
