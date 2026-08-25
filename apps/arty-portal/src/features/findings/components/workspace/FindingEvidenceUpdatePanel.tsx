import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function FindingEvidenceUpdatePanel(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Evidence Updates
</Typography>

<Typography color="text.secondary">
Track remediation evidence changes.
</Typography>

</CardContent>

</Card>

)

}
