import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function POAMWorkspace(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{fontWeight:700}}
    >
     POA&M Workspace
    </Typography>

    <Typography color="text.secondary">
     Remediation tracking and milestone management.
    </Typography>

   </CardContent>

  </Card>

 )

}
