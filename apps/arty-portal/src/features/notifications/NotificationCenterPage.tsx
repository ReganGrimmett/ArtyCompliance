import {
useEffect,
useState,
} from "react"


import {
Alert,
Box,
Card,
CardContent,
Stack,
Typography,
} from "@mui/material"


import {
getNotifications,
type NotificationReadModel,
} from "../../services/api/notifications"


import {
useArtySession,
} from "../../auth/ArtySessionContext"



export default function NotificationCenterPage(){

const {
context,
}=useArtySession()


const [
notifications,
setNotifications,
]=useState<NotificationReadModel[]>([])


const [
error,
setError,
]=useState<string|null>(null)



useEffect(()=>{

const organizationId =
context?.targetOrganizationId


if(!organizationId){

return

}


getNotifications(
organizationId
)
.then(
setNotifications
)
.catch(()=>{

setError(
"Unable to load notifications."
)

})


},[
context?.targetOrganizationId,
])



if(error){

return (
<Alert severity="error">
{error}
</Alert>
)

}



return (

<Stack spacing={2}>


<Box>

<Typography variant="h4">
Notifications
</Typography>


<Typography color="text.secondary">
Organization alerts, workflow events,
and operational updates.
</Typography>

</Box>



{
notifications.length === 0
?
(
<Alert severity="info">
No notifications available.
</Alert>
)
:
notifications.map(
notification=>(

<Card
key={
notification.notificationId
}
variant="outlined"
>

<CardContent>

<Typography variant="subtitle1">
{notification.title}
</Typography>


<Typography color="text.secondary">
{notification.message}
</Typography>


<Typography variant="caption">
{notification.severity}
</Typography>

</CardContent>

</Card>

)
)

}



</Stack>

)

}
