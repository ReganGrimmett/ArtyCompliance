import {
Stack,
Typography,
} from "@mui/material"

import type {
WorkspaceActivityEvent,
} from "../models/workspaceActivityModel"


export default function WorkspaceActivityTimeline(
props:{
events:WorkspaceActivityEvent[]
}
){

return (

<Stack spacing={1}>

{
props.events.map(
event=>(

<Stack
key={event.id}
spacing={0.25}
>

<Typography
variant="body2"
>
{event.summary}
</Typography>

<Typography
variant="caption"
color="text.secondary"
>
{event.actorName} Â· {event.action}
</Typography>

</Stack>

)
)
}

</Stack>

)

}
