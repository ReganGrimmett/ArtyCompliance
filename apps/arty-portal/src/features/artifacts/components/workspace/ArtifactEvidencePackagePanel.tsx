import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function ArtifactEvidencePackagePanel(){

return (

<Card variant="outlined">

<CardContent>

<Typography sx={{fontWeight:700}}>
Evidence Package
</Typography>

<Typography color="text.secondary">
Collection status, missing evidence, and assessment linkage.
</Typography>

</CardContent>

</Card>

)

}
