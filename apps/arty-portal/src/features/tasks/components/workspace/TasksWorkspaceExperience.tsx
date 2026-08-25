import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {
taskWorkspacePreview,
taskSummaryPreview,
} from "../../models/taskWorkspaceModel"


export default function TasksWorkspaceExperience(){

return (

<EnterpriseWorkspaceLayout

title="Tasks / My Work"

description="Manage assigned work, deadlines, remediation activities, and assessment operations."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Work Summary

</Typography>


{
taskSummaryPreview.map(
item=>(

<Typography
key={item.label}
>

{item.label}: {item.value}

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

Task Queue

</Typography>


{
taskWorkspacePreview.map(
task=>(

<Typography
key={task.id}
>

{task.title}
|
{task.status}
|
{task.priority}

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
