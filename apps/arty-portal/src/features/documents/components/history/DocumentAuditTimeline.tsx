import {
Card,
CardContent,
Typography,
} from "@mui/material"


export default function DocumentAuditTimeline(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Audit History
</Typography>

<Typography color="text.secondary">
Creation, edits, reviews, approvals, and publishing.
</Typography>

</CardContent>

</Card>

)

}
