import {
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"


import {

notificationWorkspacePreview,

notificationPreferencePreview,

automationEventPreview,

} from "../../models/notificationWorkspaceModel"



export default function NotificationsWorkspaceExperience(){

return (

<EnterpriseWorkspaceLayout

title="Notifications & Automation"

description="Manage alerts, workflow events, and notification preferences."

>

<Stack spacing={2.5}>


<Card variant="outlined">

<CardContent>

<Typography
sx={{
fontWeight:700,
}}
>

Notifications

</Typography>


{
notificationWorkspacePreview.map(
notification=>(

<Typography
key={notification.id}
>

{notification.title}
|
{notification.scope}
|
{notification.severity}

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

Preferences

</Typography>


{
notificationPreferencePreview.map(
preference=>(

<Typography
key={preference.event}
>

{preference.event}
|
{preference.channel}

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

Automation Events

</Typography>


{
automationEventPreview.map(
event=>(

<Typography
key={event.id}
>

{event.name}
|
{event.source}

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
