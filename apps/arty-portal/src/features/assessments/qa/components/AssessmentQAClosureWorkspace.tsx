import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {
assessmentQAReviewPreview,
qaCommentsPreview,
closureReadinessPreview,
} from "../models/assessmentQAWorkspaceModel"


export default function AssessmentQAClosureWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Assessment QA & Closure"

description="Review preparation readiness, QA findings, and assessment completion state."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

QA Reviews

</Typography>


{
assessmentQAReviewPreview.map(
review=>(

<Typography
key={review.id}
>

{review.title}: {review.status}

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

QA Comments

</Typography>


{
qaCommentsPreview.map(
comment=>(

<Typography
key={comment.id}
>

{comment.visibility}: {comment.message}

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

Closure Readiness

</Typography>


{
closureReadinessPreview.map(
item=>(

<Typography
key={item.item}
>

{item.item}: {item.status}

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