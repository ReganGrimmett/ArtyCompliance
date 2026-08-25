import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function ArtifactCollectionExperience(){

return (

<Card variant="outlined">

<CardContent>

<Typography
 sx={{
  fontWeight:700,
 }}
>
Artifact Collection
</Typography>

<Typography color="text.secondary">
Requested, assigned, collected, reviewed, accepted.
</Typography>

</CardContent>

</Card>

)

}
