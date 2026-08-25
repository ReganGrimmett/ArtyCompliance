import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function EvidenceRequestWorkflowPanel(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Evidence Requests
</Typography>

<Typography color="text.secondary">
Request, assign, submit, review, and accept evidence.
</Typography>

</CardContent>

</Card>

)

}
