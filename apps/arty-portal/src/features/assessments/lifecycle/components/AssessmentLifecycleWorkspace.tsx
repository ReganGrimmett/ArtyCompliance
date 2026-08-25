import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {

assessmentReadinessPreview,

assessmentClosureSnapshotPreview,

assessmentLifecycleHistoryPreview,

} from "../models/assessmentLifecycleWorkspaceModel"



export default function AssessmentLifecycleWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Assessment Lifecycle"

description="Manage assessment preparation, QA, execution, and closure workflow."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Readiness Gates

</Typography>


{
assessmentReadinessPreview.map(
metric=>(

<Typography
key={metric.label}
>

{metric.label}: {metric.value}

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

Lifecycle History

</Typography>


{
assessmentLifecycleHistoryPreview.map(
event=>(

<Typography
key={event.id}
>

{event.state}
|
{event.actor}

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

Closure Snapshot

</Typography>


{
assessmentClosureSnapshotPreview.map(
snapshot=>(

<Typography
key={snapshot.id}
>

Score: {snapshot.score}
|
Outcome: {snapshot.outcome}
|
{snapshot.status}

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
