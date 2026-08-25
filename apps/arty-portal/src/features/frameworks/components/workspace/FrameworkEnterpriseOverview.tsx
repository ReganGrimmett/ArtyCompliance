import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function FrameworkEnterpriseOverview(){

return (

<Card variant="outlined">

<CardContent>

<Typography
 sx={{
  fontWeight:700,
 }}
>
Framework Overview
</Typography>


<Typography color="text.secondary">
Metadata, versions, requirements, and assessment usage.
</Typography>

</CardContent>

</Card>

)

}
