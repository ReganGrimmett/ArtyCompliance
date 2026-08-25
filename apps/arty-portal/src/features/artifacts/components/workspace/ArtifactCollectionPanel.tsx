import {
 Card,
 CardContent,
 Typography,
} from "@mui/material"


export default function ArtifactCollectionPanel(){

 return (

  <Card variant="outlined">

   <CardContent>

    <Typography
     sx={{
      fontWeight:700,
     }}
    >
     Collection Workflow
    </Typography>


    <Typography
     color="text.secondary"
    >
     Requests, assignments, collection status, and review workflow.
    </Typography>


   </CardContent>

  </Card>

 )

}
