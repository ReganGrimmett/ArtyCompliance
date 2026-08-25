import {
Typography,
Stack,
} from "@mui/material"


export default function WorkspaceTimeline(
props:{
events:{
id:string
message:string
}[]
}
){

return (

<Stack spacing={1}>

{
props.events.map(
event =>
<Typography key={event.id}>
{event.message}
</Typography>,
)
}

</Stack>

)

}
