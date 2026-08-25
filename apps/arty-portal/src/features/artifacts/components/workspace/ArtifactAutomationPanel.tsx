import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function ArtifactAutomationPanel(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Automation Jobs
    </Typography>


    <Typography color="text.secondary">
     Artimation execution status and history.
    </Typography>


   </CardContent>

  </Card>

 )

}
