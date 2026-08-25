import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function POAMDashboard(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     POA&M Dashboard
    </Typography>


    <Typography color="text.secondary">
     Remediation tracking, milestones, ownership, and risk.
    </Typography>


   </CardContent>

  </Card>

 )

}
