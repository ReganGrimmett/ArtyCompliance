import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {

calendarWorkspacePreview,

assessmentMilestonePreview,

} from "../../models/calendarWorkspaceModel"



export default function CalendarWorkspaceExperience(){

return (

<EnterpriseWorkspaceLayout

title="Calendar"

description="Manage assessments, milestones, schedules, and operational events."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Scheduled Events

</Typography>


{
calendarWorkspacePreview.map(
event=>(

<Typography
key={event.id}
>

{event.title}
|
{event.date}
|
{event.scope}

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

Assessment Milestones

</Typography>


{
assessmentMilestonePreview.map(
milestone=>(

<Typography
key={milestone.id}
>

{milestone.name}
|
{milestone.status}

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
