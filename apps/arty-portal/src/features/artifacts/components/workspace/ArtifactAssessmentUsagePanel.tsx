import {
Card,
CardContent,
Chip,
Divider,
Stack,
Typography,
} from "@mui/material"



import {
artifactAssessmentUsagePreview,
} from "../../models/artifactAssessmentUsageModel"


type Props = {

 artifactId?:string

}


export default function ArtifactAssessmentUsagePanel(

props:Props,

){

const visibleAssessmentUsage =
artifactAssessmentUsagePreview.filter(
usage =>
!props.artifactId ||
usage.artifactId === props.artifactId
)


return (

<Card variant="outlined">

<CardContent>

<Stack spacing={2}>


<Typography
sx={{fontWeight:700}}
>
Assessment Usage
</Typography>


<Typography color="text.secondary">
Assessments, controls, and objectives consuming this artifact.
</Typography>


<Divider />


{
visibleAssessmentUsage.map(
usage=>(

<Stack
key={usage.assessmentId}
spacing={1}
>


<Typography>
{usage.assessmentName}
</Typography>


<Typography variant="body2">
Framework: {usage.framework}
</Typography>


<Typography variant="body2">
Control: {usage.controlId}
</Typography>


<Typography variant="body2">
Objective: {usage.objectiveId}
</Typography>


<Chip
label={usage.status}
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

