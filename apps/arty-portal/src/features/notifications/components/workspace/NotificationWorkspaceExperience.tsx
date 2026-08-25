import {
Stack,
} from "@mui/material"

import EnterpriseWorkspaceLayout from "../../../shared/enterprise/components/EnterpriseWorkspaceLayout"
import InteractiveWorkspaceTable from "../../../shared/enterprise/components/InteractiveWorkspaceTable"

import {
notificationWorkspacePreview,
} from "../../models/notificationWorkspaceModel"


export default function NotificationWorkspaceExperience(){

return (

<EnterpriseWorkspaceLayout

title="Notifications"

description="Review workflow alerts, reminders, and important activity."

>

<Stack spacing={2}>

<InteractiveWorkspaceTable

rows={
notificationWorkspacePreview.map(
notification=>({

id:notification.id,

name:notification.title,

status:notification.status,

})
)
}

columns={[

{
field:"name",
label:"Notification",
},

{
field:"status",
label:"Status",
},

]}

onSelect={()=>{}}

/>

</Stack>

</EnterpriseWorkspaceLayout>

)

}
