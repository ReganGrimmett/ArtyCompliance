import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function POAMEnterpriseDashboard(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
POA&M Dashboard
</Typography>

<Typography color="text.secondary">
Remediation progress, risk, milestones, and ownership.
</Typography>

</CardContent>

</Card>

)

}
