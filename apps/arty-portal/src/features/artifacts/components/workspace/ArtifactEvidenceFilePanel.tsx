import {
Card,
CardContent,
Chip,
Divider,
Stack,
Typography,
} from "@mui/material"



import {
artifactEvidenceFilePreview,
} from "../../models/artifactEvidenceFileModel"


type Props = {

 artifactId?:string

}


export default function ArtifactEvidenceFilePanel(

props:Props,

){

const visibleEvidenceFiles =
artifactEvidenceFilePreview.filter(
file =>
!props.artifactId ||
file.artifactId === props.artifactId
)


return (

<Card variant="outlined">

<CardContent>

<Stack spacing={2}>

<Typography
sx={{fontWeight:700}}
>
Evidence Files
</Typography>


<Divider />


{
visibleEvidenceFiles.map(
file=>(

<Stack
key={file.id}
spacing={1}
>

<Typography>
{file.fileName}
</Typography>


<Typography variant="body2">
Type: {file.fileType}
</Typography>


<Typography variant="body2">
Version: {file.version}
</Typography>


<Typography variant="body2">
Fingerprint: {file.fingerprint}
</Typography>


<Typography variant="body2">
Captured: {file.capturedAt}
</Typography>


<Chip
label={file.validationState}
variant="outlined"
/>


</Stack>

)

)

}

</Stack>

</CardContent>

</Card>

)

}

