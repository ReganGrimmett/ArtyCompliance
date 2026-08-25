import {
Card,
CardContent,
Chip,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {

qaIssuePreview,

qaReviewQueuePreview,

qaHistoryPreview,

calculateQAReadiness,

} from "../models/assessmentQACommandCenterModel"



export default function AssessmentQACommandCenterWorkspace(){

const readiness=
calculateQAReadiness(
qaIssuePreview
)


return (

<EnterpriseWorkspaceLayout

title="Assessment QA Command Center"

description="Manage preparation reviews, QA issues, returns, and approval readiness."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

QA Readiness

</Typography>


<Typography>

Total Issues: {readiness.totalIssues}

</Typography>


<Typography>

Open / Active: {readiness.openIssues}

</Typography>


<Typography>

Resolved: {readiness.resolvedIssues}

</Typography>


</CardContent>

</Card>



<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Review Queue

</Typography>


{
qaReviewQueuePreview.map(
item=>(

<Typography
key={item.id}
>

{item.assessment}
|
{item.stage}
|
{item.priority}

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

QA Issues

</Typography>


{
qaIssuePreview.map(
issue=>(

<Stack

key={issue.id}

sx={{
gap:1,
mb:1,
}}

>

<Typography>

{issue.title}

</Typography>


<Typography
color="text.secondary"
>

{issue.requirement}
|
{issue.owner}

</Typography>


<Chip

size="small"

label={issue.status}

/>


</Stack>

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

QA History

</Typography>


{
qaHistoryPreview.map(
event=>(

<Typography
key={event.id}
>

{event.action}
|
{event.actor}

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
