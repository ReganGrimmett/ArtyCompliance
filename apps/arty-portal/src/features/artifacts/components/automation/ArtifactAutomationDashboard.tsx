import {
Card,
CardContent,
Typography,
} from "@mui/material"


export default function ArtifactAutomationDashboard(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Automation Jobs
</Typography>

<Typography color="text.secondary">
Runner status, execution history, and generated evidence.
</Typography>

</CardContent>

</Card>

)

}
