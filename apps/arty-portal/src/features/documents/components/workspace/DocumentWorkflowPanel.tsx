import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function DocumentWorkflowPanel(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Document Workflow
    </Typography>


    <Typography color="text.secondary">
     Review, approval, publishing, and archival lifecycle.
    </Typography>


   </CardContent>

  </Card>

 )

}
