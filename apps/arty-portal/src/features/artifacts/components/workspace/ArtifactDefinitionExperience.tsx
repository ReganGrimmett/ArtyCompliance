import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function ArtifactDefinitionExperience(){

return (

<Card variant="outlined">

<CardContent>

<Typography
 sx={{
  fontWeight:700,
 }}
>
Artifact Definition
</Typography>

<Typography color="text.secondary">
Ownership, applicability, relationships, versions, and history.
</Typography>

</CardContent>

</Card>

)

}
