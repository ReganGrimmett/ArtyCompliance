import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function SSPDashboard(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     SSP Dashboard
    </Typography>


    <Typography color="text.secondary">
     Completion, versions, framework relationships, and assessment linkage.
    </Typography>


   </CardContent>

  </Card>

 )

}
