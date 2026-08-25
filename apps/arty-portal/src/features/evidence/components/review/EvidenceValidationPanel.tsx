import {
Card,
CardContent,
Typography,
} from "@mui/material"


export default function EvidenceValidationPanel(){

return (
<Card variant="outlined">
<CardContent>

<Typography sx={{fontWeight:700}}>
Evidence Validation
</Typography>

<Typography color="text.secondary">
Review evidence quality and approve assessment usage.
</Typography>

</CardContent>
</Card>
)

}
