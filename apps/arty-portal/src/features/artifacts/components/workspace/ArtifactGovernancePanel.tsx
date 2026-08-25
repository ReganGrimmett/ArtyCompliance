import {
Card,
CardContent,
Typography,
} from "@mui/material"


export default function ArtifactGovernancePanel(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Artifact Governance
</Typography>

<Typography color="text.secondary">
Lifecycle, ownership, versions, and publishing.
</Typography>

</CardContent>

</Card>

)

}
