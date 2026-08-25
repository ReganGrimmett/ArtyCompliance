import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function FindingDetailWorkspace(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Finding Detail
    </Typography>


    <Typography color="text.secondary">
     Requirements, evidence, remediation, and approvals.
    </Typography>


   </CardContent>

  </Card>

 )

}
