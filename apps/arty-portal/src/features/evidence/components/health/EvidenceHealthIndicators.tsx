import {
Card,
CardContent,
Typography,
} from "@mui/material"


export default function EvidenceHealthIndicators(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Evidence Health
</Typography>

<Typography color="text.secondary">
Missing, weak, expiring, and review-required evidence.
</Typography>

</CardContent>

</Card>

)

}
