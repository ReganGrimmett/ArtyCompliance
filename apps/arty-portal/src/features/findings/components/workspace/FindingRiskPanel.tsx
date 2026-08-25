import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function FindingRiskPanel(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Risk Management
</Typography>

<Typography color="text.secondary">
Severity, impact, likelihood, and risk acceptance.
</Typography>

</CardContent>

</Card>

)

}
