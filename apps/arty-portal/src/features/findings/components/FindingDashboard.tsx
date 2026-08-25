import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function FindingDashboard(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Findings Dashboard
    </Typography>


    <Typography color="text.secondary">
     Risk distribution, ownership, aging, and remediation status.
    </Typography>


   </CardContent>

  </Card>

 )

}
