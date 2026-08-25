import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function EvidenceTraceabilityPanel(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Traceability
    </Typography>


    <Typography color="text.secondary">
     Requirements, artifacts, assessments, and findings.
    </Typography>


   </CardContent>

  </Card>

 )

}
