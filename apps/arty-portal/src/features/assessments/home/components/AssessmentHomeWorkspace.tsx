import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {

assessmentSummaryMetrics,

assessmentResourcePreview,

assessmentActivityPreview,

assessmentNavigation,

} from "../models/assessmentHomeWorkspaceModel"



export default function AssessmentHomeWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Assessment Workspace"

description="Manage assessment lifecycle, readiness, execution, and closure."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Assessment Health

</Typography>


{
assessmentSummaryMetrics.map(
metric=>(

<Typography
key={metric.id}
>

{metric.label}: {metric.value}
|
{metric.status}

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

Assigned Resources

</Typography>


{
assessmentResourcePreview.map(
resource=>(

<Typography
key={resource.id}
>

{resource.name}
|
{resource.role}
|
{resource.scope}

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

Assessment Areas

</Typography>


{
assessmentNavigation.map(
item=>(

<Typography
key={item.id}
>

{item.label}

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

Activity Timeline

</Typography>


{
assessmentActivityPreview.map(
activity=>(

<Typography
key={activity.id}
>

{activity.event}
|
{activity.actor}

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
