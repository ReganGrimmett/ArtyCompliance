import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function ArtifactApplicabilityPanel(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Artifact Applicability
</Typography>

<Typography color="text.secondary">
Framework, technology, service agreement, and assessment scope.
</Typography>

</CardContent>

</Card>

)

}
