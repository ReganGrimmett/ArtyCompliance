import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function POAMRemediationPlanPanel(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Remediation Plan
</Typography>

<Typography color="text.secondary">
Owners, milestones, and target dates.
</Typography>

</CardContent>

</Card>

)

}
