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
getCalendarEvents,
type CalendarEventReadModel,
} from "../../services/api/calendar"



import {
useArtySession,
} from "../../auth/ArtySessionContext"



export default function CalendarWorkspacePage(){

const {
context,
}=useArtySession()



const [
events,
setEvents,
]=useState<CalendarEventReadModel[]>([])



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


getCalendarEvents(
organizationId
)
.then(
setEvents
)
.catch(()=>{

setError(
"Unable to load calendar events."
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

<Stack spacing={2.5}>


<Box>

<Typography
variant="h4"
>
Calendar
</Typography>

<Typography
color="text.secondary"
>
Assessment schedules, operational events, and upcoming activities.
</Typography>

</Box>



{
events.length === 0
?
(
<Alert severity="info">
No scheduled events.
</Alert>
)
:
events.map(
event=>(

<Card
key={
event.eventId
}
variant="outlined"
>

<CardContent>

<Typography variant="subtitle1">
{event.title}
</Typography>


<Typography color="text.secondary">
{event.eventType}
</Typography>


<Typography variant="caption">
{event.status}
</Typography>

</CardContent>

</Card>

)

)

}



</Stack>

)

}
