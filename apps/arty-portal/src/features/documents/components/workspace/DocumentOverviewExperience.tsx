import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function DocumentOverviewExperience(){

return (

<Card variant="outlined">

<CardContent>

<Typography
 sx={{
  fontWeight:700,
 }}
>
Document Overview
</Typography>


<Typography color="text.secondary">
Owner, status, version, compliance usage, and assessments.
</Typography>

</CardContent>

</Card>

)

}
