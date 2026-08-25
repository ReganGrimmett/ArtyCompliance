import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function FrameworkTraceabilityPanel(){

return (

<Card variant="outlined">

<CardContent>

<Typography
 sx={{
  fontWeight:700,
 }}
>
Framework Traceability
</Typography>


<Typography color="text.secondary">
Requirements, assessments, evidence, and findings.
</Typography>


</CardContent>

</Card>

)

}
