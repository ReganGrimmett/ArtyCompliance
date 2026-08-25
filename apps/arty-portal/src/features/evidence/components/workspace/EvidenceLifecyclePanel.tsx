import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function EvidenceLifecyclePanel(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Evidence Lifecycle
    </Typography>


    <Typography color="text.secondary">
     Requests, submission, review, acceptance, and history.
    </Typography>


   </CardContent>

  </Card>

 )

}
