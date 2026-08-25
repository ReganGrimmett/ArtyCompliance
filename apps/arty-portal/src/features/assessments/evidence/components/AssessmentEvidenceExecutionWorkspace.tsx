import {
Card,
CardContent,
Chip,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {

assessmentEvidencePreview,

evidenceRequestPreview,

calculateEvidenceHealth,

} from "../models/assessmentEvidenceExecutionModel"



export default function AssessmentEvidenceExecutionWorkspace(){

const health=
calculateEvidenceHealth(
assessmentEvidencePreview
)


return (

<EnterpriseWorkspaceLayout

title="Assessment Evidence"

description="Manage evidence readiness, requests, review states, and artifact relationships."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Evidence Health

</Typography>


<Typography>

Total Evidence: {health.total}

</Typography>


<Typography>

Ready Items: {health.ready}

</Typography>


<Typography>

Attention Required: {health.attention}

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

Evidence Items

</Typography>


{
assessmentEvidencePreview.map(
item=>(

<Stack
key={item.id}
sx={{
gap:1,
mb:1,
}}
>

<Typography>

{item.artifact}

</Typography>


<Typography
color="text.secondary"
>

{item.requirement}
|
{item.owner}

</Typography>


<Chip
size="small"
label={item.status}
/>


<Typography>

{item.health}

</Typography>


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

Evidence Requests

</Typography>


{
evidenceRequestPreview.map(
request=>(

<Typography
key={request.id}
>

{request.requirement}
|
{request.priority}
|
{request.status}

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
