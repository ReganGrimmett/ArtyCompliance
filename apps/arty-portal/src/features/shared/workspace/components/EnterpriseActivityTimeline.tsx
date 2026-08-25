import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function EnterpriseActivityTimeline(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Activity History
    </Typography>

    <Typography
     color="text.secondary"
    >
     Audit and workflow events.
    </Typography>

   </CardContent>

  </Card>

 )

}
