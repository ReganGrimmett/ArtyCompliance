import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {
assessmentDetailCards,
assessmentTimelinePreview,
} from "../../models/assessmentDetailWorkspaceModel"


export default function AssessmentDetailWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Assessment Workspace"

description="Assessment lifecycle management and readiness operations."

>

<Stack spacing={2.5}>


<Stack

direction="row"

spacing={2}

sx={{
flexWrap:"wrap",
}}

>

{
assessmentDetailCards.map(
card=>(

<Card
key={card.id}
variant="outlined"
>

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

{card.label}

</Typography>


<Typography
variant="h5"
>

{card.value}

</Typography>


</CardContent>

</Card>

)
)
}

</Stack>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Assessment Timeline

</Typography>


{
assessmentTimelinePreview.map(
item=>(

<Typography
key={item.id}
>

{item.label}: {item.status}

</Typography>

)
)
}


</CardContent>

</Card>


</Stack>

</EnterpriseWorkspaceLayout>

)

}
