import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {

taskAutomationRulesPreview,

taskHistoryPreview,

taskQueueRulesPreview,

} from "../models/taskAutomationModel"



export default function TaskAutomationWorkspace(){

return (

<EnterpriseWorkspaceLayout

title="Task Automation"

description="Manage workflow-generated tasks, assignments, and operational queues."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Automation Rules

</Typography>


{
taskAutomationRulesPreview.map(
rule=>(

<Typography
key={rule.id}
>

{rule.trigger}: {rule.taskTitle}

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

Task History

</Typography>


{
taskHistoryPreview.map(
event=>(

<Typography
key={event.id}
>

{event.action} | {event.actor}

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

Role Queues

</Typography>


{
taskQueueRulesPreview.map(
queue=>(

<Typography
key={queue.role}
>

{queue.role}: {queue.queue}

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
