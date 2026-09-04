import {
  Stack,
  Button,
  Typography,
  TextField,
  Card,
  CardContent,
} from "@mui/material"

import {
  useState,
} from "react"


type Props = {

  artifactDefinitionId?:string

  onUpload?:
    (
      input:{
        file:File
        notes:string
      }
    )=>Promise<void>

}


export default function ArtifactUploadSurface(
props:Props,
){

const [
selectedFile,
setSelectedFile,
] =
useState<File | null>(null)



const [
notes,
setNotes,
] =
useState("")


const [
uploading,
setUploading,
] =
useState(false)


const [
uploadMessage,
setUploadMessage,
] =
useState<string | null>(null)


const [
uploadError,
setUploadError,
] =
useState<string | null>(null)


const upload =
async()=>{

if(!selectedFile){
return
}


setUploading(true)

setUploadMessage(null)

setUploadError(null)

try {

await props.onUpload?.({

file:selectedFile,

notes,

})

setUploadMessage(
"Artifact upload completed.",
)

}
catch(error){

setUploadError(
"Artifact upload failed.",
)

}
finally {

setUploading(false)

}

}


return (

<Stack spacing={2}>


<Card variant="outlined">

<CardContent>

<Stack spacing={2}>


<Typography variant="h6">
Artifact Version Upload
</Typography>


<Typography variant="body2" color="text.secondary">
Upload a governed artifact version and maintain immutable version history.
</Typography>


<Stack spacing={1}>

<Button
variant="outlined"
component="label"
>
Select Artifact File

<input
hidden
type="file"
onChange={
event =>
setSelectedFile(
event.target.files?.[0] ?? null
)
}
/>

</Button>


<Typography variant="body2">

{
selectedFile
  ? selectedFile.name
  : "No file selected."
}

</Typography>

</Stack>


<Typography variant="body2" color="text.secondary">

Version number will be generated automatically from the artifact version history.

</Typography>


<TextField

label="Release Notes"

size="small"

multiline

minRows={3}

value={notes}

onChange={
event =>
setNotes(
event.target.value
)
}

/>


{uploadMessage && (
<Typography color="success.main">{uploadMessage}</Typography>
)}

{uploadError && (
<Typography color="error">{uploadError}</Typography>
)}

<Button

variant="contained"

disabled={
selectedFile === null || uploading
}

onClick={upload}

>

Upload

</Button>


</Stack>

</CardContent>

</Card>


</Stack>

)

}

