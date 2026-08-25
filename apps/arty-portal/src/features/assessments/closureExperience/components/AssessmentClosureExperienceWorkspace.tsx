import {
Card,
CardContent,
Chip,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {

closureMetrics,

finalDeterminationPreview,

immutableSnapshotPreview,

closureVisibilityPreview,

closureHistoryPreview,

} from "../models/assessmentClosureExperienceModel"



export default function AssessmentClosureExperienceWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Assessment Closure Experience"

description="Review final determination, immutable snapshots, and historical assessment state."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Final Assessment Metrics

</Typography>


{
closureMetrics.map(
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

Final Determination

</Typography>


{
finalDeterminationPreview.map(
item=>(

<Stack
key={item.id}
sx={{
gap:1,
}}
>

<Typography>

Outcome: {item.outcome}

</Typography>


<Typography>

Score: {item.score}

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

Immutable Snapshot

</Typography>


{
immutableSnapshotPreview.map(
snapshot=>(

<Stack
key={snapshot.id}
sx={{
gap:1,
}}
>

<Typography>

Version {snapshot.version}

</Typography>


<Chip
size="small"
label={
snapshot.immutable
?
"Immutable"
:
"Editable"
}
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

Visibility Rules

</Typography>


{
closureVisibilityPreview.map(
visibility=>(

<Typography
key={visibility.audience}
>

{visibility.audience}:
{visibility.visibleInformation.join(", ")}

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

Closure History

</Typography>


{
closureHistoryPreview.map(
event=>(

<Typography
key={event.id}
>

{event.event}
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
