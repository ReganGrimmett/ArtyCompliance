import {
Card,
CardContent,
Typography,
} from "@mui/material"


export default function ArtifactOwnershipPanel(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Artifact Ownership
</Typography>

<Typography color="text.secondary">
Provider protected and organization managed content.
</Typography>

</CardContent>

</Card>

)

}
