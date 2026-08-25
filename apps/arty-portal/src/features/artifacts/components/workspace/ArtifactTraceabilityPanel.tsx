import {
Card,
CardContent,
Typography,
} from "@mui/material"

export default function ArtifactTraceabilityPanel(){

return (
<Card variant="outlined">
<CardContent>

<Typography sx={{fontWeight:700}}>
Artifact Traceability
</Typography>

<Typography color="text.secondary">
Requirements, objectives, evidence, assessments, and findings.
</Typography>

</CardContent>
</Card>
)

}
