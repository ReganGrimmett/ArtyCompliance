import {
 Button,
 Card,
 CardContent,
 Divider,
 Stack,
 TextField,
 Typography,
 Chip,
} from "@mui/material"

import {
 useState,
} from "react"

import {
 createArtifactWorkspaceArtifact,
} from "../../models/artifactWorkspaceCommands"


type Props = {

 artifactDefinitionId?:string

 organizationId?:string

 onUploaded?:()=>void

}


export default function ArtifactUploadPanel(
props:Props,
){

const [
file,
setFile,
] =
useState<File | null>(null)


const [
version,
setVersion,
] =
useState("1.0")


const [
notes,
setNotes,
] =
useState("")


const [
status,
setStatus,
] =
useState("")


const [
loading,
setLoading,
] =
useState(false)


const ready =
!!file &&
!!props.artifactDefinitionId &&
!!props.organizationId &&
version.trim().length > 0


async function uploadArtifact(){

if(!ready || !file){

return

}

setLoading(true)

setStatus("")


try {

await createArtifactWorkspaceArtifact({

organizationId:
props.organizationId!,

artifactDefinitionId:
props.artifactDefinitionId!,

file,

notes,

})


setStatus(
"Artifact upload registered."
)

props.onUploaded?.()

}

catch {

setStatus(
"Artifact upload failed."
)

}

finally {

setLoading(false)

}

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
Upload Evidence Artifact
</Typography>


<Typography color="text.secondary">
Upload governed evidence with version and audit metadata.
</Typography>


<Divider />


<input
type="file"
onChange={
event =>
setFile(
event.target.files?.[0] ?? null
)
}
/>


{
file &&
<Chip
label={
`Selected: ${file.name}`
}
/>
}


<TextField
label="Artifact Version"
value={version}
onChange={
event =>
setVersion(
event.target.value
)
}
/>


<TextField
label="Upload Notes"
multiline
rows={3}
value={notes}
onChange={
event =>
setNotes(
event.target.value
)
}
/>


<Button
variant="contained"
disabled={
!ready ||
loading
}
onClick={
uploadArtifact
}
>
{
loading
?
"Uploading..."
:
"Upload Artifact"
}
</Button>


{
status &&
<Typography
variant="body2"
>
{status}
</Typography>
}


{
!ready &&
<Typography
variant="body2"
color="text.secondary"
>
Select a file and complete required metadata before uploading.
</Typography>
}


</Stack>

</CardContent>

</Card>

)

}
