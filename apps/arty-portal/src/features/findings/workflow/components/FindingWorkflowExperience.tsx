import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {
findingHistoryPreview,
findingAssignmentPreview,
} from "../models/findingWorkflowModel"


export default function FindingWorkflowExperience(){

return (

<EnterpriseWorkspaceLayout

title="Finding Detail"

description="Manage remediation lifecycle, ownership, history, and verification."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Assignment

</Typography>


{
findingAssignmentPreview.map(
item=>(

<Typography
key={item.findingId}
>

{item.assignedTo}: {item.role}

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

History

</Typography>


{
findingHistoryPreview.map(
entry=>(

<Typography
key={entry.id}
>

{entry.action}
|
{entry.actor}
|
{entry.timestamp}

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
