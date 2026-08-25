import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {

preparationPackagePreview,

qaReviewPreview,

submissionHistoryPreview,

} from "../models/assessmentPreparationQAModel"



export default function AssessmentPreparationQAWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Preparation Package & QA"

description="Manage assessment readiness, submission, quality review, and return workflows."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Preparation Package

</Typography>


{
preparationPackagePreview.map(
item=>(

<Typography
key={item.id}
>

{item.name}
|
{item.category}
|
{item.status}

</Typography>

)
)

}

</CardContent>

</Card>



<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

QA Review Items

</Typography>


{
qaReviewPreview.map(
item=>(

<Typography
key={item.id}
>

{item.issue}
|
{item.severity}
|
{item.status}

</Typography>

)
)

}

</CardContent>

</Card>



<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Submission History

</Typography>


{
submissionHistoryPreview.map(
item=>(

<Typography
key={item.id}
>

{item.action}
|
{item.actor}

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
