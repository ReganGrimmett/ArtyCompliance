import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function POAMRemediationWorkspace(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Remediation Workspace
    </Typography>


    <Typography color="text.secondary">
     Milestones, progress, validation, and closure.
    </Typography>


   </CardContent>

  </Card>

 )

}
