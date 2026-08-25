import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {

closureFormPreview,

closureSnapshotPreview,

closureHistoryPreview,

} from "../models/assessmentClosureWorkspaceModel"



export default function AssessmentClosureWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Assessment Closure"

description="Review final determination, closure records, and immutable assessment snapshots."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Final Determination

</Typography>


<Typography>

Score: {closureFormPreview.finalScore}

</Typography>


<Typography>

Outcome: {closureFormPreview.outcome}

</Typography>


<Typography>

{closureFormPreview.assessmentNotes}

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

Immutable Snapshot

</Typography>


{
closureSnapshotPreview.map(
snapshot=>(

<Typography
key={snapshot.id}
>

Version {snapshot.version}
|
{snapshot.score}
|
{snapshot.outcome}
|
Immutable: {snapshot.immutable.toString()}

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
