import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function WorkflowActionPanel(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Workflow Actions
</Typography>

<Typography color="text.secondary">
Permission-aware lifecycle actions.
</Typography>

</CardContent>

</Card>

)

}
