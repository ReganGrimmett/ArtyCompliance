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
        version:string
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

version,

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


<Typography variant="subtitle1">
Artifact File
</Typography>


<Typography variant="body2">
Upload a new immutable artifact version.
</Typography>


<input

type="file"

onChange={
event =>
setSelectedFile(
event.target.files?.[0] ?? null
)
}

/>


<TextField

label="Version"

size="small"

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
